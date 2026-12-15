using dotnet_movie_api.Databace;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dotnet_movie_api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261213235600_SetScreenLayoutStraight")]
    public partial class SetScreenLayoutStraight : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE `Screens` SET `LayoutStyle` = 'Rectangular';");
            migrationBuilder.Sql(
                "ALTER TABLE `Screens` ALTER COLUMN `LayoutStyle` SET DEFAULT 'Rectangular';");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE `Screens` SET `LayoutStyle` = 'Curved';");
            migrationBuilder.Sql(
                "ALTER TABLE `Screens` ALTER COLUMN `LayoutStyle` SET DEFAULT 'Curved';");
        }
    }
}
