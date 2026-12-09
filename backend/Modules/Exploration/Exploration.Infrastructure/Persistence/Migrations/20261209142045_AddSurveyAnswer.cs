using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSurveyAnswer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SurveyAnswers",
                schema: "exploration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SurveyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TouristId = table.Column<Guid>(type: "uuid", nullable: false),
                    Choices_Difficulties = table.Column<string[]>(type: "text[]", nullable: false),
                    Choices_Tags = table.Column<List<string>>(type: "text[]", nullable: false),
                    Choices_Location_Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Choices_Location_Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Choices_Transport = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SurveyAnswers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SurveyAnswers_SurveyId_TouristId",
                schema: "exploration",
                table: "SurveyAnswers",
                columns: new[] { "SurveyId", "TouristId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SurveyAnswers",
                schema: "exploration");
        }
    }
}
