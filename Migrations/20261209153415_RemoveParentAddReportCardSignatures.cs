using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeFirdausPortal.Migrations
{
    /// <inheritdoc />
    public partial class RemoveParentAddReportCardSignatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The StudentId index cannot be dropped while it backs the foreign key, so create
            // the replacement composite indexes first and leave the original in place.
            migrationBuilder.DropColumn(
                name: "ParentEmail",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "ParentViewedAt",
                table: "ReportCards");

            migrationBuilder.AddColumn<DateTime>(
                name: "TeacherSignedAt",
                table: "ReportCards",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "Students",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "ReportCards",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ProprietorSignature",
                table: "ReportCards",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateTime>(
                name: "ProprietorSignedAt",
                table: "ReportCards",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TeacherSignature",
                table: "ReportCards",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Term",
                table: "Attendances",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Session",
                table: "Attendances",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "Attendances",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Students_ClassName_IsActive",
                table: "Students",
                columns: new[] { "ClassName", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportCards_ClassName_IsPublished",
                table: "ReportCards",
                columns: new[] { "ClassName", "IsPublished" });

            migrationBuilder.CreateIndex(
                name: "IX_NavigationAudits_Timestamp",
                table: "NavigationAudits",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_LoginAudits_Timestamp",
                table: "LoginAudits",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_ClassName_Date",
                table: "Attendances",
                columns: new[] { "ClassName", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_StudentId_Term_Session",
                table: "Attendances",
                columns: new[] { "StudentId", "Term", "Session" });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_WeekStart",
                table: "Attendances",
                column: "WeekStart");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Students_ClassName_IsActive",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_ReportCards_ClassName_IsPublished",
                table: "ReportCards");

            migrationBuilder.DropIndex(
                name: "IX_NavigationAudits_Timestamp",
                table: "NavigationAudits");

            migrationBuilder.DropIndex(
                name: "IX_LoginAudits_Timestamp",
                table: "LoginAudits");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_ClassName_Date",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_StudentId_Term_Session",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_WeekStart",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "ProprietorSignature",
                table: "ReportCards");

            migrationBuilder.DropColumn(
                name: "ProprietorSignedAt",
                table: "ReportCards");

            migrationBuilder.DropColumn(
                name: "TeacherSignature",
                table: "ReportCards");

            migrationBuilder.DropColumn(
                name: "TeacherSignedAt",
                table: "ReportCards");

            migrationBuilder.AddColumn<DateTime>(
                name: "ParentViewedAt",
                table: "ReportCards",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "Students",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ParentEmail",
                table: "Students",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "ReportCards",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Term",
                table: "Attendances",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Session",
                table: "Attendances",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "ClassName",
                table: "Attendances",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
