using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameNewsAggregator.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CachedSummaries",
                columns: table => new
                {
                    GameName = table.Column<string>(type: "TEXT", nullable: false),
                    Json = table.Column<string>(type: "TEXT", nullable: false),
                    GeneratedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CachedSummaries", x => x.GameName);
                });

            migrationBuilder.CreateTable(
                name: "CollectionMetadata",
                columns: table => new
                {
                    GameName = table.Column<string>(type: "TEXT", nullable: false),
                    LastCollectedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionMetadata", x => x.GameName);
                });

            migrationBuilder.CreateTable(
                name: "ContentItems",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Source = table.Column<string>(type: "TEXT", nullable: false),
                    ExternalId = table.Column<string>(type: "TEXT", nullable: false),
                    Url = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    ContentSnippet = table.Column<string>(type: "TEXT", nullable: true),
                    Author = table.Column<string>(type: "TEXT", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    GameName = table.Column<string>(type: "TEXT", nullable: false),
                    CollectedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ContentHash = table.Column<string>(type: "TEXT", nullable: false),
                    IsComment = table.Column<bool>(type: "INTEGER", nullable: false),
                    ParentExternalId = table.Column<string>(type: "TEXT", nullable: true),
                    ThreadUrl = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentItems", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContentItems_GameName",
                table: "ContentItems",
                column: "GameName");

            migrationBuilder.CreateIndex(
                name: "IX_ContentItems_Source_ExternalId",
                table: "ContentItems",
                columns: new[] { "Source", "ExternalId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CachedSummaries");

            migrationBuilder.DropTable(
                name: "CollectionMetadata");

            migrationBuilder.DropTable(
                name: "ContentItems");
        }
    }
}
