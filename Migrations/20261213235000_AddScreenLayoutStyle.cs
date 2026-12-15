using dotnet_movie_api.Databace;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dotnet_movie_api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261213235000_AddScreenLayoutStyle")]
    public partial class AddScreenLayoutStyle : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LayoutStyle",
                table: "Screens",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Curved")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LayoutStyle",
                table: "Screens");
        }
    }
}
