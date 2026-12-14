using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHH_Demo_WinCC.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "LIRReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MachineName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MachineStopDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Temperature = table.Column<double>(type: "float", nullable: false),
                    Pressure = table.Column<double>(type: "float", nullable: false),
                    MotorRPM = table.Column<int>(type: "int", nullable: false),
                    Vibration = table.Column<double>(type: "float", nullable: false),
                    ProductionCount = table.Column<int>(type: "int", nullable: false),
                    RejectedProducts = table.Column<int>(type: "int", nullable: false),
                    MachineSpeed = table.Column<double>(type: "float", nullable: false),
                    MachineStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AlarmDetails = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PdfFile = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    PdfFileName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GeneratedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmailSent = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LIRReports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MachineReadings",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MachineName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Temperature = table.Column<double>(type: "float", nullable: false),
                    Pressure = table.Column<double>(type: "float", nullable: false),
                    MotorRPM = table.Column<int>(type: "int", nullable: false),
                    ProductionCount = table.Column<int>(type: "int", nullable: false),
                    MachineStatus = table.Column<int>(type: "int", nullable: false),
                    HighTemperatureAlarm = table.Column<bool>(type: "bit", nullable: false),
                    Vibration = table.Column<double>(type: "float", nullable: false),
                    RejectedProducts = table.Column<int>(type: "int", nullable: false),
                    MachineSpeed = table.Column<double>(type: "float", nullable: false),
                    LowPressureAlarm = table.Column<bool>(type: "bit", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MachineReadings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LIRReports");

            migrationBuilder.DropTable(
                name: "MachineReadings",
                schema: "dbo");
        }
    }
}
