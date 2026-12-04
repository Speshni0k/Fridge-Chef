using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fridge_Chef.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFavorites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFavorite",
                table: "Recipes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Before this, every recipe was listed under "My recipes", so existing ones stay there.
            migrationBuilder.Sql("UPDATE \"Recipes\" SET \"IsFavorite\" = true;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsFavorite",
                table: "Recipes");
        }
    }
}
