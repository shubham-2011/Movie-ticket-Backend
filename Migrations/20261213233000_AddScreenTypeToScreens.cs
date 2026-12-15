using dotnet_movie_api.Databace;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dotnet_movie_api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261213233000_AddScreenTypeToScreens")]
    public partial class AddScreenTypeToScreens : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ScreenType",
                table: "Screens",
                type: "varchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "2D")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScreenType",
                table: "Screens");
        }
    }
}
