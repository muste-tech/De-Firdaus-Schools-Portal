using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeFirdausPortal.Migrations
{
    /// <inheritdoc />
    public partial class StudentSubjectUniquePerTerm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Term must be indexable (varchar) before it can join the unique index.
            migrationBuilder.AlterColumn<string>(
                name: "Term",
                table: "StudentSubjects",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            // Create the new per-term unique index FIRST: its (StudentId, SubjectId)
            // prefix can back the foreign keys, which is what allows the old
            // two-column unique index to be dropped afterwards.
            migrationBuilder.CreateIndex(
                name: "IX_StudentSubjects_StudentId_SubjectId_Term",
                table: "StudentSubjects",
                columns: new[] { "StudentId", "SubjectId", "Term" },
                unique: true);

            migrationBuilder.DropIndex(
                name: "IX_StudentSubjects_StudentId_SubjectId",
                table: "StudentSubjects");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Recreate the old index first so the foreign keys stay backed, then
            // drop the per-term one and return Term to longtext.
            migrationBuilder.CreateIndex(
                name: "IX_StudentSubjects_StudentId_SubjectId",
                table: "StudentSubjects",
                columns: new[] { "StudentId", "SubjectId" },
                unique: true);

            migrationBuilder.DropIndex(
                name: "IX_StudentSubjects_StudentId_SubjectId_Term",
                table: "StudentSubjects");

            migrationBuilder.AlterColumn<string>(
                name: "Term",
                table: "StudentSubjects",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
