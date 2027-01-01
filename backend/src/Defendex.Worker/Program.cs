using Defendex.Infrastructure;
using Defendex.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDefendexInfrastructure(builder.Configuration);
builder.Services.AddHostedService<WazuhSyncWorker>();

var host = builder.Build();
host.Run();
