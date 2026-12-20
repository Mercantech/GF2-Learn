using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GF2Learn.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SaveExerciseDraftsAndReading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "curriculum_reads",
                columns: table => new
                {
                    UserSub = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ContentSlug = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curriculum_reads", x => new { x.UserSub, x.ContentSlug });
                });

            migrationBuilder.CreateTable(
                name: "exercise_workspaces",
                columns: table => new
                {
                    UserSub = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ContentSlug = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    PartIndex = table.Column<int>(type: "integer", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    Draft = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exercise_workspaces", x => new { x.UserSub, x.ContentSlug, x.PartIndex });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "curriculum_reads");

            migrationBuilder.DropTable(
                name: "exercise_workspaces");
        }
    }
}
