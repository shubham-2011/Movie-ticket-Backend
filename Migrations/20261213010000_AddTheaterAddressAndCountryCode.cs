using dotnet_movie_api.Databace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dotnet_movie_api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261213010000_AddTheaterAddressAndCountryCode")]
    public partial class AddTheaterAddressAndCountryCode : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CountryCode",
                table: "Locations",
                type: "varchar(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "IN");

            migrationBuilder.AddColumn<string>(
                name: "FormattedAddress",
                table: "Theaters",
                type: "varchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GooglePlaceId",
                table: "Theaters",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Locality",
                table: "Theaters",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "Theaters",
                type: "varchar(15)",
                maxLength: 15,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CountryCode", table: "Locations");
            migrationBuilder.DropColumn(name: "FormattedAddress", table: "Theaters");
            migrationBuilder.DropColumn(name: "GooglePlaceId", table: "Theaters");
            migrationBuilder.DropColumn(name: "Locality", table: "Theaters");
            migrationBuilder.DropColumn(name: "PostalCode", table: "Theaters");
        }

        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
            new SnapshotBuilder().Build(modelBuilder);
        }

        private sealed class SnapshotBuilder : AppDbContextModelSnapshot
        {
            public void Build(ModelBuilder modelBuilder) => BuildModel(modelBuilder);
        }
    }
}
