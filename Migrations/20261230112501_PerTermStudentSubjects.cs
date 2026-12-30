using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeFirdausPortal.Migrations
{
    /// <inheritdoc />
    public partial class PerTermStudentSubjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Term",
                table: "StudentSubjects",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Term",
                table: "StudentSubjects");
        }
    }
}
