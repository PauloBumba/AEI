using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AEI.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddProvincePopulation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Population",
                table: "Provinces",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Population",
                table: "Provinces");
        }
    }
}
