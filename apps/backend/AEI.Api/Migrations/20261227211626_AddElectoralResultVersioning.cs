using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AEI.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddElectoralResultVersioning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SupersedesId",
                table: "OfficialResults",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Version",
                table: "OfficialResults",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoteCategory",
                table: "OfficialResults",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OfficialResults_SupersedesId",
                table: "OfficialResults",
                column: "SupersedesId");

            migrationBuilder.AddForeignKey(
                name: "FK_OfficialResults_OfficialResults_SupersedesId",
                table: "OfficialResults",
                column: "SupersedesId",
                principalTable: "OfficialResults",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OfficialResults_OfficialResults_SupersedesId",
                table: "OfficialResults");

            migrationBuilder.DropIndex(
                name: "IX_OfficialResults_SupersedesId",
                table: "OfficialResults");

            migrationBuilder.DropColumn(
                name: "SupersedesId",
                table: "OfficialResults");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "OfficialResults");

            migrationBuilder.DropColumn(
                name: "VoteCategory",
                table: "OfficialResults");
        }
    }
}
