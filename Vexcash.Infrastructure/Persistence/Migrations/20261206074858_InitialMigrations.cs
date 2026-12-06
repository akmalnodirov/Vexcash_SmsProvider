using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vexcash.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PhoneNumber_Value = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                    table.CheckConstraint("CK_Customer_DeletionState", "\"IsDeleted\" = (\"DeletedAt\" IS NOT NULL)");
                });

            migrationBuilder.CreateTable(
                name: "SmsMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessingStatus = table.Column<string>(type: "text", nullable: false),
                    DeliveryStatus = table.Column<string>(type: "text", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreditId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientPhoneNumber = table.Column<string>(type: "text", nullable: false),
                    Sender = table.Column<string>(type: "text", nullable: false),
                    Body = table.Column<string>(type: "text", nullable: false),
                    CustomerName = table.Column<string>(type: "text", nullable: false),
                    CreditNumber = table.Column<string>(type: "text", nullable: false),
                    CreditAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreditCurrency = table.Column<string>(type: "text", nullable: false),
                    CreditDueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TemplateName = table.Column<string>(type: "text", nullable: false),
                    ClientId = table.Column<string>(type: "text", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "text", nullable: false),
                    RequestHash = table.Column<string>(type: "text", nullable: false),
                    Provider = table.Column<string>(type: "text", nullable: false),
                    ProviderReference = table.Column<string>(type: "text", nullable: false),
                    ProviderIdempotencyKey = table.Column<string>(type: "text", nullable: false),
                    ProviderMessageId = table.Column<string>(type: "text", nullable: true),
                    ProviderStatus = table.Column<string>(type: "text", nullable: true),
                    ProviderStatusAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastErrorCode = table.Column<string>(type: "text", nullable: true),
                    LastErrorMessage = table.Column<string>(type: "text", nullable: true),
                    ProviderRequest = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmsMessages", x => x.Id);
                    table.CheckConstraint("ck_sms_messages_attempt_count", "\"AttemptCount\" >= 0");
                    table.CheckConstraint("ck_sms_messages_body", "btrim(\"Body\") <> ''");
                    table.CheckConstraint("ck_sms_messages_delivery_status", "\"DeliveryStatus\" IN ('NotAvailable', 'AwaitingDelivery', 'Delivered', 'DeliveryFailed', 'Expired')");
                    table.CheckConstraint("ck_sms_messages_processing_status", "\"ProcessingStatus\" IN ('Pending', 'Processing', 'RetryPending', 'Submitted', 'Failed', 'UnknownOutcome')");
                });

            migrationBuilder.CreateTable(
                name: "SmsTemplate",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Body = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NormalizedName = table.Column<string>(type: "text", nullable: true, computedColumnSql: "lower(\"Name\")", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmsTemplate", x => x.Id);
                    table.CheckConstraint("ck_sms_templates_body", "btrim(\"Body\") <> ''");
                    table.CheckConstraint("ck_sms_templates_deleted_at", "\"IsDeleted\" = (\"DeletedAt\" IS NOT NULL)");
                    table.CheckConstraint("ck_sms_templates_deleted_inactive", "NOT \"IsDeleted\" OR NOT \"IsActive\"");
                    table.CheckConstraint("ck_sms_templates_name", "\"Name\" <> '' AND \"Name\" = btrim(\"Name\")");
                });

            migrationBuilder.CreateTable(
                name: "Credits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreditNumber_Value = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Amount_Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Amount_Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Credits", x => x.Id);
                    table.UniqueConstraint("AK_Credits_Id_CustomerId", x => new { x.Id, x.CustomerId });
                    table.CheckConstraint("CK_Credit_DeletionState", "\"IsDeleted\" = (\"DeletedAt\" IS NOT NULL)");
                    table.CheckConstraint("CK_Credit_EuroCurrency", "\"Amount_Currency\" = 'EUR'");
                    table.CheckConstraint("CK_Credit_PositiveAmount", "\"Amount_Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_Credits_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SmsMessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                    table.CheckConstraint("CK_OutboxMessage_AttemptCount", "\"AttemptCount\" >= 0");
                    table.CheckConstraint("CK_OutboxMessage_PublicationState", "(\"Status\" = 'Pending' AND \"PublishedAt\" IS NULL)\r\nOR\r\n(\"Status\" = 'Published' AND \"PublishedAt\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_OutboxMessages_SmsMessages_SmsMessageId",
                        column: x => x.SmsMessageId,
                        principalTable: "SmsMessages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SmsMessageHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SmsMessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "text", nullable: false),
                    EventTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "text", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: true),
                    Detail = table.Column<string>(type: "text", nullable: true),
                    ProviderMessageId = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmsMessageHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmsMessageHistory_SmsMessages_SmsMessageId",
                        column: x => x.SmsMessageId,
                        principalTable: "SmsMessages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Credits_CreditNumber_Value",
                table: "Credits",
                column: "CreditNumber_Value",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Credits_CustomerId_DueDate",
                table: "Credits",
                columns: new[] { "CustomerId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_PhoneNumber_Value",
                table: "Customers",
                column: "PhoneNumber_Value",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_SmsMessageId",
                table: "OutboxMessages",
                column: "SmsMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Status_NextAttemptAt",
                table: "OutboxMessages",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Status_PublishedAt",
                table: "OutboxMessages",
                columns: new[] { "Status", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SmsMessageHistory_SmsMessageId",
                table: "SmsMessageHistory",
                column: "SmsMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_SmsMessages_ProcessingStatus_NextAttemptAt",
                table: "SmsMessages",
                columns: new[] { "ProcessingStatus", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "ux_sms_messages_client_id_idempotency_key",
                table: "SmsMessages",
                columns: new[] { "ClientId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_sms_messages_provider_idempotency_key",
                table: "SmsMessages",
                columns: new[] { "Provider", "ProviderIdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_sms_messages_provider_message_id",
                table: "SmsMessages",
                columns: new[] { "Provider", "ProviderMessageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_sms_templates_normalized_name",
                table: "SmsTemplate",
                column: "NormalizedName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Credits");

            migrationBuilder.DropTable(
                name: "OutboxMessages");

            migrationBuilder.DropTable(
                name: "SmsMessageHistory");

            migrationBuilder.DropTable(
                name: "SmsTemplate");

            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropTable(
                name: "SmsMessages");
        }
    }
}
