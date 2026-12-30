using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSurveyIsSuggestionAnnounced : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSuggestionAnnounced",
                schema: "exploration",
                table: "Surveys",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "exploration",
                table: "Surveys",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            // Surveys that already have enough answers count as announced, so their authors, who already see the
            // suggestion on the results page, get no late notification.
            // 5 is SurveyResults.MinimumAnswersForTourSuggestion at the time of writing; it stays 5 here if the constant changes.
            migrationBuilder.Sql(
                """
                UPDATE exploration."Surveys" AS survey
                SET "IsSuggestionAnnounced" = TRUE
                WHERE (SELECT COUNT(*) FROM exploration."SurveyAnswers" AS answer WHERE answer."SurveyId" = survey."Id") >= 5;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSuggestionAnnounced",
                schema: "exploration",
                table: "Surveys");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "exploration",
                table: "Surveys");
        }
    }
}
