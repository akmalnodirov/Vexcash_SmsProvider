using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vexcash.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSmsMessageRelationShipsAndConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "SmsMessages",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.CreateIndex(
                name: "IX_SmsMessages_CreditId_CustomerId",
                table: "SmsMessages",
                columns: new[] { "CreditId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_SmsMessages_CustomerId",
                table: "SmsMessages",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_SmsMessages_TemplateId",
                table: "SmsMessages",
                column: "TemplateId");

            migrationBuilder.AddForeignKey(
                name: "FK_SmsMessages_Credits_CreditId_CustomerId",
                table: "SmsMessages",
                columns: new[] { "CreditId", "CustomerId" },
                principalTable: "Credits",
                principalColumns: new[] { "Id", "CustomerId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SmsMessages_Customers_CustomerId",
                table: "SmsMessages",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SmsMessages_SmsTemplate_TemplateId",
                table: "SmsMessages",
                column: "TemplateId",
                principalTable: "SmsTemplate",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SmsMessages_Credits_CreditId_CustomerId",
                table: "SmsMessages");

            migrationBuilder.DropForeignKey(
                name: "FK_SmsMessages_Customers_CustomerId",
                table: "SmsMessages");

            migrationBuilder.DropForeignKey(
                name: "FK_SmsMessages_SmsTemplate_TemplateId",
                table: "SmsMessages");

            migrationBuilder.DropIndex(
                name: "IX_SmsMessages_CreditId_CustomerId",
                table: "SmsMessages");

            migrationBuilder.DropIndex(
                name: "IX_SmsMessages_CustomerId",
                table: "SmsMessages");

            migrationBuilder.DropIndex(
                name: "IX_SmsMessages_TemplateId",
                table: "SmsMessages");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "SmsMessages");
        }
    }
}
