using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AetherView.App.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ArvProject> Projects => Set<ArvProject>();

    public DbSet<ImageAsset> Images => Set<ImageAsset>();

    public DbSet<BlindAssignment> BlindAssignments => Set<BlindAssignment>();

    public DbSet<ArvTrial> Trials => Set<ArvTrial>();

    public DbSet<TrialJudgement> TrialJudgements => Set<TrialJudgement>();

    public DbSet<PredictionResult> PredictionResults => Set<PredictionResult>();

    public DbSet<FeedbackResult> FeedbackResults => Set<FeedbackResult>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
