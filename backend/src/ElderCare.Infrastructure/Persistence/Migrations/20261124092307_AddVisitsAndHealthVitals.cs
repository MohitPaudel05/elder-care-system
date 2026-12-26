using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElderCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVisitsAndHealthVitals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "visits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    elderly_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nurse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assignment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    scheduled_date = table.Column<DateOnly>(type: "date", nullable: false),
                    visited_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    general_condition = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    observations = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    requires_attention = table.Column<bool>(type: "boolean", nullable: false),
                    attention_details = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_visits", x => x.id);
                    table.ForeignKey(
                        name: "fk_visits_elderly_profiles_elderly_id",
                        column: x => x.elderly_id,
                        principalTable: "elderly",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_visits_nurse_assignments_assignment_id",
                        column: x => x.assignment_id,
                        principalTable: "nurse_assignments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_visits_users_nurse_id",
                        column: x => x.nurse_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "health_vitals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    visit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    elderly_id = table.Column<Guid>(type: "uuid", nullable: false),
                    systolic_bp = table.Column<int>(type: "integer", nullable: true),
                    diastolic_bp = table.Column<int>(type: "integer", nullable: true),
                    blood_sugar = table.Column<decimal>(type: "numeric", nullable: true),
                    blood_sugar_context = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    heart_rate = table.Column<int>(type: "integer", nullable: true),
                    temperature_celsius = table.Column<decimal>(type: "numeric", nullable: true),
                    sp_o2 = table.Column<int>(type: "integer", nullable: true),
                    weight_kg = table.Column<decimal>(type: "numeric", nullable: true),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_health_vitals", x => x.id);
                    table.ForeignKey(
                        name: "fk_health_vitals_visits_visit_id",
                        column: x => x.visit_id,
                        principalTable: "visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_health_vitals_elderly_id",
                table: "health_vitals",
                column: "elderly_id");

            migrationBuilder.CreateIndex(
                name: "ix_health_vitals_recorded_at",
                table: "health_vitals",
                column: "recorded_at");

            migrationBuilder.CreateIndex(
                name: "ix_health_vitals_visit_id",
                table: "health_vitals",
                column: "visit_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_visits_assignment_id",
                table: "visits",
                column: "assignment_id");

            migrationBuilder.CreateIndex(
                name: "ix_visits_elderly_id",
                table: "visits",
                column: "elderly_id");

            migrationBuilder.CreateIndex(
                name: "ix_visits_nurse_id",
                table: "visits",
                column: "nurse_id");

            migrationBuilder.CreateIndex(
                name: "ix_visits_scheduled_date",
                table: "visits",
                column: "scheduled_date");

            migrationBuilder.CreateIndex(
                name: "ix_visits_status",
                table: "visits",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "health_vitals");

            migrationBuilder.DropTable(
                name: "visits");
        }
    }
}
