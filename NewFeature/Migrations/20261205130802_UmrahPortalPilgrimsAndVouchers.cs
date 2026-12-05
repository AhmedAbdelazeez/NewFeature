using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewFeature.Migrations
{
    /// <inheritdoc />
    public partial class UmrahPortalPilgrimsAndVouchers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UmrahPilgrims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgentNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AgentName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    SubAgentCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SubAgentName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    AgentCountry = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    GroupNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GroupName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PilgrimNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nationality = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Gender = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    EntryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArrivalFlight = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EntryPort = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ExitDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepartureFlight = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ExitPort = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    StayDays = table.Column<int>(type: "int", nullable: true),
                    ProgrammeDays = table.Column<int>(type: "int", nullable: true),
                    RemainingStayDays = table.Column<int>(type: "int", nullable: true),
                    VisaIssueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VisaType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Exited = table.Column<bool>(type: "bit", nullable: false),
                    IndividualB2C = table.Column<bool>(type: "bit", nullable: false),
                    InKingdom = table.Column<bool>(type: "bit", nullable: false),
                    PresencePeriod = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    VisaExtended = table.Column<bool>(type: "bit", nullable: false),
                    UmrahPermitIssued = table.Column<bool>(type: "bit", nullable: false),
                    RawdahPermitAdded = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmrahPilgrims", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UmrahVouchers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VoucherNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AgentName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    AgentNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SubAgentName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    SubAgentCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    GroupNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    GroupName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Pilgrims = table.Column<int>(type: "int", nullable: false),
                    IssueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    GroundServices = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EServices = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    VisaFees = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Insurance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Enrichment = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Additional = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Transport = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Hotels = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MakkahHotels = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MadinahHotels = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ProgrammeDays = table.Column<int>(type: "int", nullable: true),
                    ReturnedToUmrahCompany = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmrahVouchers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UmrahPilgrims_EntryDate",
                table: "UmrahPilgrims",
                column: "EntryDate");

            migrationBuilder.CreateIndex(
                name: "IX_UmrahPilgrims_GroupNumber",
                table: "UmrahPilgrims",
                column: "GroupNumber");

            migrationBuilder.CreateIndex(
                name: "IX_UmrahPilgrims_PilgrimNumber",
                table: "UmrahPilgrims",
                column: "PilgrimNumber");

            migrationBuilder.CreateIndex(
                name: "IX_UmrahVouchers_IssueDate",
                table: "UmrahVouchers",
                column: "IssueDate");

            migrationBuilder.CreateIndex(
                name: "IX_UmrahVouchers_VoucherNumber",
                table: "UmrahVouchers",
                column: "VoucherNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UmrahPilgrims");

            migrationBuilder.DropTable(
                name: "UmrahVouchers");
        }
    }
}
