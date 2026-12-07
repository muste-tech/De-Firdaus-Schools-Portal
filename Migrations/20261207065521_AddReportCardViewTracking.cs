using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeFirdausPortal.Migrations
{
    /// <inheritdoc />
    public partial class AddReportCardViewTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ParentViewedAt",
                table: "ReportCards",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StudentViewedAt",
                table: "ReportCards",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ParentViewedAt",
                table: "ReportCards");

            migrationBuilder.DropColumn(
                name: "StudentViewedAt",
                table: "ReportCards");
        }
    }
}
