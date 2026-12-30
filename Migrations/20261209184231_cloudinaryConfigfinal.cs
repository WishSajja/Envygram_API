using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Envygram_API.Migrations
{
    /// <inheritdoc />
    public partial class cloudinaryConfigfinal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Relationship",
                table: "AspNetUsers",
                newName: "RelationshipStatus");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RelationshipStatus",
                table: "AspNetUsers",
                newName: "Relationship");
        }
    }
}
