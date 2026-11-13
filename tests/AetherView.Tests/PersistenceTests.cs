using AetherView.App.Data;
using AetherView.App.Data.Repositories;
using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using AetherView.App.Domain.Results;
using AetherView.App.Services.Randomization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AetherView.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public async Task MigrationAndProtocolLock_PersistProjectAssignmentAndAuditAtomically()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        TestDbContextFactory contextFactory = new(options);
        AppDatabaseInitializer initializer = new(contextFactory);
        ImageRepository imageRepository = new(contextFactory, initializer);
        ProjectRepository projectRepository = new(contextFactory, initializer);
        DateTimeOffset now = new(2026, 11, 13, 12, 0, 0, TimeSpan.FromHours(1));
        ImageAsset warmImage = TestProjectFactory.CreateImage(ImageTemperature.Warm, now);
        ImageAsset coldImage = TestProjectFactory.CreateImage(ImageTemperature.Cold, now);
        await imageRepository.AddAsync(warmImage);
        await imageRepository.AddAsync(coldImage);
        ArvProject project = new(
            Guid.NewGuid(),
            "Persistence test",
            "Which outcome will occur?",
            "Outcome A",
            "Outcome B",
            now.AddHours(1),
            now.AddHours(2),
            4,
            "protocol-v1",
            "scoring-v1",
            now);
        await projectRepository.AddAsync(project);
        BlindAssignmentService assignmentService = new(new TestClock(now));
        DomainResult<BlindAssignment> assignmentResult = assignmentService.Create(
            project.Id,
            warmImage,
            coldImage);

        Assert.True(assignmentResult.IsSuccess);
        DomainResult lockResult = await projectRepository.LockProtocolAsync(
            project.Id,
            Assert.IsType<BlindAssignment>(assignmentResult.Value),
            now);

        Assert.True(lockResult.IsSuccess);
        ArvProject persistedProject = Assert.IsType<ArvProject>(
            await projectRepository.GetByIdAsync(project.Id));
        BlindAssignment persistedAssignment = Assert.IsType<BlindAssignment>(
            persistedProject.ProtectedAssignment);

        Assert.Equal(ArvProjectStatus.ProtocolLocked, persistedProject.Status);
        Assert.True(persistedProject.HasLockedAssignment);
        Assert.Equal(now.ToUniversalTime(), persistedAssignment.CreatedAt);
        Assert.Equal(AuditEventType.ProjectCreated, persistedProject.AuditEvents[0].Type);
        Assert.Equal(AuditEventType.ProtocolLocked, persistedProject.AuditEvents[^1].Type);
        Assert.Equal(
            project.Id,
            Assert.Single(await projectRepository.GetRecentProjectsAsync(10, CancellationToken.None)).Id);

        await new AppDatabaseInitializer(contextFactory).InitializeAsync();
    }

    [Fact]
    public async Task ProtocolLock_WhenAssignmentReferencesMissingImage_RollsBackProjectChanges()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        TestDbContextFactory contextFactory = new(options);
        AppDatabaseInitializer initializer = new(contextFactory);
        ProjectRepository projectRepository = new(contextFactory, initializer);
        DateTimeOffset now = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);
        ArvProject project = new(
            Guid.NewGuid(),
            "Atomicity test",
            "Which outcome will occur?",
            "Outcome A",
            "Outcome B",
            now.AddHours(1),
            now.AddHours(2),
            4,
            "protocol-v1",
            "scoring-v1",
            now);
        await projectRepository.AddAsync(project);
        BlindAssignmentService assignmentService = new(new TestClock(now));
        DomainResult<BlindAssignment> assignmentResult = assignmentService.Create(
            project.Id,
            TestProjectFactory.CreateImage(ImageTemperature.Warm, now),
            TestProjectFactory.CreateImage(ImageTemperature.Cold, now));

        await Assert.ThrowsAsync<DbUpdateException>(() => projectRepository.LockProtocolAsync(
            project.Id,
            Assert.IsType<BlindAssignment>(assignmentResult.Value),
            now));

        ArvProject persistedProject = Assert.IsType<ArvProject>(
            await projectRepository.GetByIdAsync(project.Id));
        Assert.Equal(ArvProjectStatus.Draft, persistedProject.Status);
        Assert.False(persistedProject.HasLockedAssignment);
        Assert.Equal(AuditEventType.ProjectCreated, Assert.Single(persistedProject.AuditEvents).Type);
    }

    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(CreateDbContext());
        }
    }
}
