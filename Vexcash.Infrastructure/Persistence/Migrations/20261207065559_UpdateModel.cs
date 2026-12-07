using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vexcash.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SmsMessages_SmsTemplate_TemplateId",
                table: "SmsMessages");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SmsTemplate",
                table: "SmsTemplate");

            migrationBuilder.RenameTable(
                name: "SmsTemplate",
                newName: "SmsTemplates");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SmsTemplates",
                table: "SmsTemplates",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SmsMessages_SmsTemplates_TemplateId",
                table: "SmsMessages",
                column: "TemplateId",
                principalTable: "SmsTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SmsMessages_SmsTemplates_TemplateId",
                table: "SmsMessages");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SmsTemplates",
                table: "SmsTemplates");

            migrationBuilder.RenameTable(
                name: "SmsTemplates",
                newName: "SmsTemplate");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SmsTemplate",
                table: "SmsTemplate",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SmsMessages_SmsTemplate_TemplateId",
                table: "SmsMessages",
                column: "TemplateId",
                principalTable: "SmsTemplate",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
