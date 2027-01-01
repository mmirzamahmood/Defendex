using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Environment = Defendex.Domain.Environment;

namespace Defendex.Infrastructure.Persistence;

/// <summary>
/// Deterministic synthetic demo seed. All hostnames, users, alerts and
/// findings are invented. Demo passwords are documented in the README and
/// must never be used outside a local demo.
/// </summary>
public static class SeedData
{
    public static readonly Guid DemoEnvironmentId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly (string Email, string Password, string DisplayName, string Role)[] DemoUsers =
    [
        ("admin@defendex.local", "Admin!234", "Demo Administrator", DefendexRoles.Administrator),
        ("lead@defendex.local", "Lead!2345", "Demo Security Lead", DefendexRoles.SecurityLead),
        ("analyst@defendex.local", "Analyst!234", "Demo Security Analyst", DefendexRoles.SecurityAnalyst),
        ("auditor@defendex.local", "Auditor!234", "Demo Auditor", DefendexRoles.Auditor),
        ("viewer@defendex.local", "Viewer!234", "Demo Management Viewer", DefendexRoles.ManagementViewer)
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<DefendexDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var synthetic = services.GetRequiredService<ISyntheticTelemetryAdapter>();
        var ingestion = services.GetRequiredService<ITelemetryIngestionService>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Defendex.Seed");

        await db.Database.EnsureCreatedAsync(cancellationToken);

        foreach (var role in DefendexRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        if (await db.Environments.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Defendex database already seeded; skipping demo seed.");
            return;
        }

        var now = DateTime.UtcNow;
        db.Environments.Add(new Environment
        {
            Id = DemoEnvironmentId,
            Name = "Demo Lab",
            Description = "Synthetic demonstration environment. No real telemetry.",
            CreatedAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);

        var usersByRole = new Dictionary<string, ApplicationUser>();
        foreach (var (email, password, displayName, role) in DemoUsers)
        {
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName,
                IsActive = true,
                EnvironmentId = DemoEnvironmentId,
                CreatedAtUtc = now
            };
            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed demo user {email}: " +
                    string.Join(" ", created.Errors.Select(e => e.Description)));
            }

            await userManager.AddToRoleAsync(user, role);
            usersByRole[role] = user;
        }

        var agents = synthetic.GenerateAgents(now, 12);
        await ingestion.UpsertAgentsAsync(DemoEnvironmentId, agents, cancellationToken);

        var alerts = synthetic.GenerateAlerts(now, 120);
        await ingestion.IngestAlertsAsync(
            DemoEnvironmentId, "Synthetic", alerts, checkpoint: "synthetic-seed-v1", cancellationToken);

        // Wazuh integration exists but is honestly NotConfigured until a lab is connected.
        db.Integrations.Add(new Integration
        {
            EnvironmentId = DemoEnvironmentId,
            Name = "Wazuh",
            Type = "Wazuh",
            Health = IntegrationHealth.NotConfigured,
            LastError = "Not configured. Provide indexer and manager credentials to enable."
        });
        await db.SaveChangesAsync(cancellationToken);

        await SeedWorkflowStateAsync(db, usersByRole, now, cancellationToken);
        await SeedVulnerabilitiesAsync(db, now, cancellationToken);
        await SeedIncidentsAsync(db, usersByRole, now, cancellationToken);

        db.AuditEvents.Add(new AuditEvent
        {
            EnvironmentId = DemoEnvironmentId,
            ActorName = "system",
            Action = "demo.seed",
            TargetType = "Environment",
            TargetId = DemoEnvironmentId.ToString(),
            Outcome = "Succeeded",
            CreatedAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Defendex synthetic demo data seeded.");
    }

    private static async Task SeedWorkflowStateAsync(
        DefendexDbContext db, Dictionary<string, ApplicationUser> usersByRole, DateTime now,
        CancellationToken cancellationToken)
    {
        var analyst = usersByRole[DefendexRoles.SecurityAnalyst];
        var lead = usersByRole[DefendexRoles.SecurityLead];
        var alerts = await db.Alerts
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(40)
            .ToListAsync(cancellationToken);

        for (var i = 0; i < alerts.Count; i++)
        {
            var alert = alerts[i];
            switch (i % 5)
            {
                case 0:
                    alert.Status = AlertWorkflowStatus.Acknowledged;
                    alert.AcknowledgedAtUtc = now.AddHours(-2);
                    alert.AssigneeId = analyst.Id;
                    alert.AssigneeName = analyst.DisplayName;
                    break;
                case 1:
                    alert.Status = AlertWorkflowStatus.Investigating;
                    alert.AssigneeId = analyst.Id;
                    alert.AssigneeName = analyst.DisplayName;
                    alert.Disposition = AlertDisposition.NeedsReview;
                    break;
                case 2:
                    alert.Status = AlertWorkflowStatus.Assigned;
                    alert.AssigneeId = lead.Id;
                    alert.AssigneeName = lead.DisplayName;
                    break;
                case 3:
                    alert.Status = AlertWorkflowStatus.Resolved;
                    alert.Disposition = i % 10 == 3
                        ? AlertDisposition.FalsePositive
                        : AlertDisposition.TruePositive;
                    break;
            }

            alert.UpdatedAtUtc = now;
        }

        var notedAlert = alerts.FirstOrDefault();
        if (notedAlert is not null)
        {
            db.AlertNotes.Add(new AlertNote
            {
                AlertId = notedAlert.Id,
                AuthorId = analyst.Id,
                AuthorName = analyst.DisplayName,
                Body = "Synthetic demo note: evidence reviewed, awaiting asset owner confirmation.",
                CreatedAtUtc = now.AddHours(-1)
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedVulnerabilitiesAsync(
        DefendexDbContext db, DateTime now, CancellationToken cancellationToken)
    {
        var assets = await db.Assets.OrderBy(a => a.Name).ToListAsync(cancellationToken);
        var random = new Random(2027);
        string[] packages =
            ["openssl", "curl", "nginx", "openssh-server", "python3", "nodejs", "sudo", "glibc"];
        var severities = new[]
        {
            DefendexPriority.Critical, DefendexPriority.High, DefendexPriority.Medium,
            DefendexPriority.Low
        };

        for (var i = 0; i < 25; i++)
        {
            var asset = assets[i % assets.Count];
            db.Vulnerabilities.Add(new VulnerabilityFinding
            {
                EnvironmentId = DemoEnvironmentId,
                AssetId = asset.Id,
                SourceId = $"synthetic-vuln-{i + 1:000}",
                PackageName = packages[random.Next(packages.Length)],
                InstalledVersion = $"1.{random.Next(0, 9)}.{random.Next(0, 20)}",
                FixedVersion = $"1.{random.Next(10, 15)}.0",
                CveId = $"CVE-2026-{10000 + i}",
                Severity = severities[random.Next(severities.Length)],
                Status = i % 5 == 0 ? VulnerabilityStatus.InRemediation : VulnerabilityStatus.Open,
                DetectedAtUtc = now.AddDays(-random.Next(0, 20)),
                SourceReference = $"synthetic-vuln-doc-{i + 1:000}"
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedIncidentsAsync(
        DefendexDbContext db, Dictionary<string, ApplicationUser> usersByRole, DateTime now,
        CancellationToken cancellationToken)
    {
        var analyst = usersByRole[DefendexRoles.SecurityAnalyst];
        var lead = usersByRole[DefendexRoles.SecurityLead];
        var highAlerts = await db.Alerts
            .Include(a => a.Asset)
            .Where(a => a.Priority == DefendexPriority.Critical || a.Priority == DefendexPriority.High)
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(18)
            .ToListAsync(cancellationToken);

        (string Title, IncidentStatus Status, DefendexPriority Severity)[] definitions =
        [
            ("Synthetic: repeated failed logins on lab endpoints", IncidentStatus.Triage, DefendexPriority.High),
            ("Synthetic: suspicious process pattern under review", IncidentStatus.InProgress, DefendexPriority.Critical),
            ("Synthetic: file integrity changes after patch window", IncidentStatus.Contained, DefendexPriority.Medium),
            ("Synthetic: new local account creation checks", IncidentStatus.New, DefendexPriority.High),
            ("Synthetic: web probe pattern correlated across assets", IncidentStatus.Resolved, DefendexPriority.Medium),
            ("Synthetic: privilege escalation pattern closed as benign lab test", IncidentStatus.Closed, DefendexPriority.Low)
        ];

        for (var i = 0; i < definitions.Length; i++)
        {
            var (title, status, severity) = definitions[i];
            var owner = i % 2 == 0 ? analyst : lead;
            var incident = new Incident
            {
                EnvironmentId = DemoEnvironmentId,
                Title = title,
                Summary = "Synthetic demonstration incident linked to synthetic alerts. " +
                          "No real system or user is involved.",
                Severity = severity,
                Status = status,
                OwnerId = owner.Id,
                OwnerName = owner.DisplayName,
                CreatedAtUtc = now.AddDays(-(definitions.Length - i)),
                UpdatedAtUtc = now.AddHours(-i * 3),
                ClosedAtUtc = status == IncidentStatus.Closed ? now.AddDays(-1) : null
            };
            db.Incidents.Add(incident);
            incident.Activity.Add(new IncidentActivity
            {
                IncidentId = incident.Id,
                ActorId = owner.Id,
                ActorName = owner.DisplayName,
                Action = "incident.created",
                Details = "Incident created from synthetic demo alerts.",
                CreatedAtUtc = incident.CreatedAtUtc
            });
            if (status != IncidentStatus.New)
            {
                incident.Activity.Add(new IncidentActivity
                {
                    IncidentId = incident.Id,
                    ActorId = owner.Id,
                    ActorName = owner.DisplayName,
                    Action = "incident.transition",
                    Details = $"New -> {status} (synthetic demo).",
                    CreatedAtUtc = incident.UpdatedAtUtc
                });
            }

            foreach (var alert in highAlerts.Skip(i * 3).Take(3))
            {
                incident.IncidentAlerts.Add(new IncidentAlert
                {
                    IncidentId = incident.Id,
                    AlertId = alert.Id,
                    LinkedAtUtc = now
                });
                if (alert.AssetId is { } assetId &&
                    incident.IncidentAssets.All(x => x.AssetId != assetId))
                {
                    incident.IncidentAssets.Add(new IncidentAsset
                    {
                        IncidentId = incident.Id,
                        AssetId = assetId,
                        LinkedAtUtc = now
                    });
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
