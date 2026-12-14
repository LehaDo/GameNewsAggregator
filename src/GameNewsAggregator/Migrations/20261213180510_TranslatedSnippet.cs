using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameNewsAggregator.Migrations
{
    /// <inheritdoc />
    public partial class TranslatedSnippet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TranslatedSnippet",
                table: "ContentItems",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TranslatedSnippet",
                table: "ContentItems");
        }
    }
}
