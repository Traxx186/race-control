using Microsoft.EntityFrameworkCore.Migrations;
using RaceControl.Database.Entities;

#nullable disable

namespace RaceControl.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddNewSessionTypeColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:message_category", "car_event,drs,flag,other,safety_car,session_status")
                .Annotation("Npgsql:Enum:message_scope", "driver,sector,track")
                .Annotation("Npgsql:Enum:session_type", "practice,qualifying,race,sprint_qualifying,sprint_shootout")
                .OldAnnotation("Npgsql:Enum:message_category", "car_event,drs,flag,other,safety_car,session_status")
                .OldAnnotation("Npgsql:Enum:message_scope", "driver,sector,track");

            migrationBuilder.AddColumn<SessionType>(
                name: "types",
                table: "sessions",
                type: "session_type",
                nullable: false,
                defaultValue: SessionType.Practice);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "types",
                table: "sessions");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:message_category", "car_event,drs,flag,other,safety_car,session_status")
                .Annotation("Npgsql:Enum:message_scope", "driver,sector,track")
                .OldAnnotation("Npgsql:Enum:message_category", "car_event,drs,flag,other,safety_car,session_status")
                .OldAnnotation("Npgsql:Enum:message_scope", "driver,sector,track")
                .OldAnnotation("Npgsql:Enum:session_type", "practice,qualifying,race,sprint_qualifying,sprint_shootout");
        }
    }
}
