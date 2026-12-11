using Microsoft.EntityFrameworkCore.Migrations;
using RaceControl.Database.Entities;

#nullable disable

namespace RaceControl.Database.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOldSessionTypeColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Parse the old string column into the session_type enum before dropping it.
            // The enum labels are the snake_cased SessionType names.
            migrationBuilder.Sql("""
                UPDATE sessions
                SET types = (
                    CASE replace(lower(trim(type)), ' ', '')
                        WHEN 'practice' THEN 'practice'
                        WHEN 'qualifying' THEN 'qualifying'
                        WHEN 'race' THEN 'race'
                        WHEN 'sprintqualifying' THEN 'sprint_qualifying'
                        WHEN 'sprintshootout' THEN 'sprint_shootout'
                        ELSE 'practice'
                    END
                )::session_type
                """);

            migrationBuilder.DropColumn(
                name: "type",
                table: "sessions");

            migrationBuilder.RenameColumn(
                name: "types",
                table: "sessions",
                newName: "type"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "type",
                table: "sessions",
                newName: "types"
            );

            migrationBuilder.AddColumn<string>(
                name: "type",
                table: "sessions",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true
            );

            migrationBuilder.Sql("UPDATE sessions SET type = types::text");

            migrationBuilder.AlterColumn<string>(
                name: "type",
                table: "sessions",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false
            );
        }
    }
}
