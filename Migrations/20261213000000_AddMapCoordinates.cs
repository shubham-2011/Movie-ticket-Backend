using dotnet_movie_api.Databace;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dotnet_movie_api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261213000000_AddMapCoordinates")]
    public partial class AddMapCoordinates : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Lat",
                table: "Locations",
                type: "double",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Lng",
                table: "Locations",
                type: "double",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Lat",
                table: "Theaters",
                type: "double",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Lng",
                table: "Theaters",
                type: "double",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Lat", table: "Locations");
            migrationBuilder.DropColumn(name: "Lng", table: "Locations");
            migrationBuilder.DropColumn(name: "Lat", table: "Theaters");
            migrationBuilder.DropColumn(name: "Lng", table: "Theaters");
        }
    }
}
