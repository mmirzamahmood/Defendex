using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure;
using Defendex.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddDefendexInfrastructure(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Cookie authentication: HttpOnly, SameSite=Lax, Secure outside Development.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "defendex.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                  ?? ["http://localhost:5173"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy => policy
        .WithOrigins(corsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

builder.Services.AddAuthorization(options =>
{
    // Management viewers see aggregates only; alert-level reads exclude them.
    options.AddPolicy("AlertRead", policy => policy.RequireRole(
        DefendexRoles.SecurityAnalyst, DefendexRoles.SecurityLead,
        DefendexRoles.Administrator, DefendexRoles.Auditor));
    options.AddPolicy("Triage", policy => policy.RequireRole(
        DefendexRoles.SecurityAnalyst, DefendexRoles.SecurityLead));
    options.AddPolicy("AuditRead", policy => policy.RequireRole(
        DefendexRoles.SecurityLead, DefendexRoles.Administrator, DefendexRoles.Auditor));
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(DefendexRoles.Administrator));
    options.AddPolicy("Export", policy => policy.RequireRole(
        DefendexRoles.SecurityAnalyst, DefendexRoles.SecurityLead, DefendexRoles.Administrator));
    options.AddPolicy("AssignableRead", policy => policy.RequireRole(
        DefendexRoles.SecurityAnalyst, DefendexRoles.SecurityLead, DefendexRoles.Administrator));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0
        }));
    options.AddPolicy("export", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.User.Identity?.Name ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0
        }));
    options.AddPolicy("integration-test", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.User.Identity?.Name ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0
        }));
});

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            DomainRuleException => (StatusCodes.Status400BadRequest, "Request not allowed"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
        };
        context.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred. Use the correlation id when reporting it."
                : exception?.Message,
            Instance = context.Request.Path
        };
        problem.Extensions["correlationId"] =
            context.Items.TryGetValue("CorrelationId", out var value) ? value : context.TraceIdentifier;
        await context.Response.WriteAsJsonAsync(problem);
    });
});

// Correlation id on every response; recorded with audit events.
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
                        ?? Guid.NewGuid().ToString("N");
    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-Id"] = correlationId;
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors("frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health/live", () => Results.Ok(new { status = "live" })).AllowAnonymous();
app.MapGet("/health/ready", async (DefendexDbContext db, CancellationToken cancellationToken) =>
{
    var canConnect = await db.Database.CanConnectAsync(cancellationToken);
    return canConnect
        ? Results.Ok(new { status = "ready" })
        : Results.Json(new { status = "not-ready" }, statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.MapControllers();

// Demo seed: synthetic data only. Disable with Demo:Seed=false.
if (app.Configuration.GetValue("Demo:Seed", true))
{
    using var scope = app.Services.CreateScope();
    await SeedData.SeedAsync(scope.ServiceProvider);
}
else
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<DefendexDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.Run();
