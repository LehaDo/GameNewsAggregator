using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameNewsAggregator.Migrations
{
    /// <inheritdoc />
    public partial class SummaryHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CachedSummaries",
                table: "CachedSummaries");

            migrationBuilder.AddColumn<string>(
                name: "Id",
                table: "CachedSummaries",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CachedSummaries",
                table: "CachedSummaries",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_CachedSummaries_GameName",
                table: "CachedSummaries",
                column: "GameName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CachedSummaries",
                table: "CachedSummaries");

            migrationBuilder.DropIndex(
                name: "IX_CachedSummaries_GameName",
                table: "CachedSummaries");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "CachedSummaries");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CachedSummaries",
                table: "CachedSummaries",
                column: "GameName");
        }
    }
}
