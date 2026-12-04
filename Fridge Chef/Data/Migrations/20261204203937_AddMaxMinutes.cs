using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fridge_Chef.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMaxMinutes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxMinutes",
                table: "Recipes",
                type: "integer",
                nullable: false,
                defaultValue: 30);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxMinutes",
                table: "Recipes");
        }
    }
}
