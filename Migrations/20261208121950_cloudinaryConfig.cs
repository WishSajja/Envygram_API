using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Envygram_API.Migrations
{
    /// <inheritdoc />
    public partial class cloudinaryConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "About",
                table: "AspNetUsers",
                newName: "ProfilePicturePublicId");

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoverPicturePublicId",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Country",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CoverPicturePublicId",
                table: "AspNetUsers");

            migrationBuilder.RenameColumn(
                name: "ProfilePicturePublicId",
                table: "AspNetUsers",
                newName: "About");
        }
    }
}
