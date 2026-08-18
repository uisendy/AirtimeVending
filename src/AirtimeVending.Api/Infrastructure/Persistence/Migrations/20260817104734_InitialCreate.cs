using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AirtimeVending.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ledger_accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ledger_accounts", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "vends",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                client_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                msisdn = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                network = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                amount_minor = table.Column<long>(type: "bigint", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_vends", x => x.id);
                table.CheckConstraint("ck_vends_amount_positive", "amount_minor > 0");
            });

        migrationBuilder.CreateTable(
            name: "ledger_journals",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                vend_id = table.Column<Guid>(type: "uuid", nullable: false),
                posting_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ledger_journals", x => x.id);
                table.ForeignKey(
                    name: "FK_ledger_journals_vends_vend_id",
                    column: x => x.vend_id,
                    principalTable: "vends",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "operator_attempts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                vend_id = table.Column<Guid>(type: "uuid", nullable: false),
                attempt_number = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                operator_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                error_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                error_description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_operator_attempts", x => x.id);
                table.ForeignKey(
                    name: "FK_operator_attempts_vends_vend_id",
                    column: x => x.vend_id,
                    principalTable: "vends",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ledger_entries",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                side = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                amount_minor = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ledger_entries", x => x.id);
                table.CheckConstraint("ck_ledger_entries_amount_positive", "amount_minor > 0");
                table.ForeignKey(
                    name: "FK_ledger_entries_ledger_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "ledger_accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ledger_entries_ledger_journals_journal_id",
                    column: x => x.journal_id,
                    principalTable: "ledger_journals",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "ledger_accounts",
            columns: new[] { "id", "code", "name" },
            values: new object[,]
            {
                { new Guid("11111111-1111-1111-1111-111111111111"), "AGENT_WALLET_LIABILITY", "Agent wallet liability" },
                { new Guid("22222222-2222-2222-2222-222222222222"), "VEND_SUSPENSE_LIABILITY", "Vend suspense liability" },
                { new Guid("33333333-3333-3333-3333-333333333333"), "OPERATOR_PAYABLE", "Operator payable" }
            });

        migrationBuilder.CreateIndex(
            name: "ux_ledger_accounts_code",
            table: "ledger_accounts",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ledger_entries_account_id",
            table: "ledger_entries",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_ledger_entries_journal_id",
            table: "ledger_entries",
            column: "journal_id");

        migrationBuilder.CreateIndex(
            name: "ux_ledger_journals_vend_posting",
            table: "ledger_journals",
            columns: new[] { "vend_id", "posting_type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_operator_attempts_vend_attempt",
            table: "operator_attempts",
            columns: new[] { "vend_id", "attempt_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_vends_client_reference",
            table: "vends",
            column: "client_reference",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ledger_entries");

        migrationBuilder.DropTable(
            name: "operator_attempts");

        migrationBuilder.DropTable(
            name: "ledger_accounts");

        migrationBuilder.DropTable(
            name: "ledger_journals");

        migrationBuilder.DropTable(
            name: "vends");
    }
}
