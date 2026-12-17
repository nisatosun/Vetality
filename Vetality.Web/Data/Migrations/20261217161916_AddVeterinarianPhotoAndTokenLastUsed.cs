using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vetality.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinarianPhotoAndTokenLastUsed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoPath",
                table: "Veterinarians",
                type: "character varying(260)",
                maxLength: 260,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastUsedAt",
                table: "McpAccessTokens",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoPath",
                table: "Veterinarians");

            migrationBuilder.DropColumn(
                name: "LastUsedAt",
                table: "McpAccessTokens");
        }
    }
}
