using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AetherView.App.Data.Migrations;

/// <inheritdoc />
public partial class _20261113103949_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Images",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                StorageKey = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Temperature = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Images", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Projects",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Question = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                OutcomeAName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                OutcomeBName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                EventStartsAt = table.Column<long>(type: "INTEGER", nullable: false),
                FeedbackAvailableAt = table.Column<long>(type: "INTEGER", nullable: false),
                PlannedTrialCount = table.Column<int>(type: "INTEGER", nullable: false),
                Status = table.Column<int>(type: "INTEGER", nullable: false),
                ProtocolVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                ScoringAlgorithmVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                UpdatedAt = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Projects", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AuditEvents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                Type = table.Column<int>(type: "INTEGER", nullable: false),
                OccurredAt = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditEvents", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditEvents_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "BlindAssignments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                WarmImageId = table.Column<Guid>(type: "TEXT", nullable: false),
                ColdImageId = table.Column<Guid>(type: "TEXT", nullable: false),
                OutcomeAImageId = table.Column<Guid>(type: "TEXT", nullable: false),
                OutcomeBImageId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BlindAssignments", x => x.Id);
                table.ForeignKey(
                    name: "FK_BlindAssignments_Images_ColdImageId",
                    column: x => x.ColdImageId,
                    principalTable: "Images",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BlindAssignments_Images_OutcomeAImageId",
                    column: x => x.OutcomeAImageId,
                    principalTable: "Images",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BlindAssignments_Images_OutcomeBImageId",
                    column: x => x.OutcomeBImageId,
                    principalTable: "Images",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BlindAssignments_Images_WarmImageId",
                    column: x => x.WarmImageId,
                    principalTable: "Images",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BlindAssignments_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "FeedbackResults",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                ActualOutcome = table.Column<int>(type: "INTEGER", nullable: false),
                RevealedImageId = table.Column<Guid>(type: "TEXT", nullable: false),
                AvailableAt = table.Column<long>(type: "INTEGER", nullable: false),
                RevealedAt = table.Column<long>(type: "INTEGER", nullable: false),
                WasPredictionCorrect = table.Column<bool>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FeedbackResults", x => x.Id);
                table.ForeignKey(
                    name: "FK_FeedbackResults_Images_RevealedImageId",
                    column: x => x.RevealedImageId,
                    principalTable: "Images",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FeedbackResults_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PredictionResults",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                OutcomeAPoints = table.Column<decimal>(type: "TEXT", nullable: false),
                OutcomeBPoints = table.Column<decimal>(type: "TEXT", nullable: false),
                Decision = table.Column<int>(type: "INTEGER", nullable: false),
                SignalDifference = table.Column<decimal>(type: "TEXT", nullable: false),
                AlgorithmVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                CalculatedAt = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PredictionResults", x => x.Id);
                table.ForeignKey(
                    name: "FK_PredictionResults_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Trials",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                SequenceNumber = table.Column<int>(type: "INTEGER", nullable: false),
                Status = table.Column<int>(type: "INTEGER", nullable: false),
                StartedAt = table.Column<long>(type: "INTEGER", nullable: true),
                CompletedAt = table.Column<long>(type: "INTEGER", nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 10000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Trials", x => x.Id);
                table.ForeignKey(
                    name: "FK_Trials_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TrialJudgements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                TrialId = table.Column<Guid>(type: "TEXT", nullable: false),
                SelectedImageId = table.Column<Guid>(type: "TEXT", nullable: false),
                Confidence = table.Column<decimal>(type: "TEXT", nullable: false),
                JudgedAt = table.Column<long>(type: "INTEGER", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TrialJudgements", x => x.Id);
                table.ForeignKey(
                    name: "FK_TrialJudgements_Images_SelectedImageId",
                    column: x => x.SelectedImageId,
                    principalTable: "Images",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TrialJudgements_Trials_TrialId",
                    column: x => x.TrialId,
                    principalTable: "Trials",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditEvents_ProjectId_OccurredAt",
            table: "AuditEvents",
            columns: new[] { "ProjectId", "OccurredAt" });

        migrationBuilder.CreateIndex(
            name: "IX_BlindAssignments_ColdImageId",
            table: "BlindAssignments",
            column: "ColdImageId");

        migrationBuilder.CreateIndex(
            name: "IX_BlindAssignments_OutcomeAImageId",
            table: "BlindAssignments",
            column: "OutcomeAImageId");

        migrationBuilder.CreateIndex(
            name: "IX_BlindAssignments_OutcomeBImageId",
            table: "BlindAssignments",
            column: "OutcomeBImageId");

        migrationBuilder.CreateIndex(
            name: "IX_BlindAssignments_ProjectId",
            table: "BlindAssignments",
            column: "ProjectId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_BlindAssignments_WarmImageId",
            table: "BlindAssignments",
            column: "WarmImageId");

        migrationBuilder.CreateIndex(
            name: "IX_FeedbackResults_ProjectId",
            table: "FeedbackResults",
            column: "ProjectId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FeedbackResults_RevealedImageId",
            table: "FeedbackResults",
            column: "RevealedImageId");

        migrationBuilder.CreateIndex(
            name: "IX_Images_StorageKey",
            table: "Images",
            column: "StorageKey",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PredictionResults_ProjectId",
            table: "PredictionResults",
            column: "ProjectId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Projects_FeedbackAvailableAt",
            table: "Projects",
            column: "FeedbackAvailableAt");

        migrationBuilder.CreateIndex(
            name: "IX_Projects_Status",
            table: "Projects",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_TrialJudgements_SelectedImageId",
            table: "TrialJudgements",
            column: "SelectedImageId");

        migrationBuilder.CreateIndex(
            name: "IX_TrialJudgements_TrialId",
            table: "TrialJudgements",
            column: "TrialId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Trials_ProjectId_SequenceNumber",
            table: "Trials",
            columns: new[] { "ProjectId", "SequenceNumber" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditEvents");

        migrationBuilder.DropTable(
            name: "BlindAssignments");

        migrationBuilder.DropTable(
            name: "FeedbackResults");

        migrationBuilder.DropTable(
            name: "PredictionResults");

        migrationBuilder.DropTable(
            name: "TrialJudgements");

        migrationBuilder.DropTable(
            name: "Images");

        migrationBuilder.DropTable(
            name: "Trials");

        migrationBuilder.DropTable(
            name: "Projects");
    }
}
