using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElderCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNurseProfilesAndAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "nurse_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    elderly_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nurse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    visit_frequency_per_week = table.Column<int>(type: "integer", nullable: false),
                    recurring_days = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nurse_assignments", x => x.id);
                    table.ForeignKey(
                        name: "fk_nurse_assignments_elderly_profiles_elderly_id",
                        column: x => x.elderly_id,
                        principalTable: "elderly",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_nurse_assignments_users_nurse_id",
                        column: x => x.nurse_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nurse_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    license_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    qualification = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    years_of_experience = table.Column<int>(type: "integer", nullable: false),
                    specialization = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    service_area = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    is_available = table.Column<bool>(type: "boolean", nullable: false),
                    bio = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nurse_profiles", x => x.id);
                    table.ForeignKey(
                        name: "fk_nurse_profiles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_nurse_assignments_elderly_id",
                table: "nurse_assignments",
                column: "elderly_id");

            migrationBuilder.CreateIndex(
                name: "ix_nurse_assignments_is_active",
                table: "nurse_assignments",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_nurse_assignments_nurse_id",
                table: "nurse_assignments",
                column: "nurse_id");

            migrationBuilder.CreateIndex(
                name: "ix_nurse_profiles_license_number",
                table: "nurse_profiles",
                column: "license_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_nurse_profiles_user_id",
                table: "nurse_profiles",
                column: "user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "nurse_assignments");

            migrationBuilder.DropTable(
                name: "nurse_profiles");
        }
    }
}
