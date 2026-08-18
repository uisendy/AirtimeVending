using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirtimeVending.Infrastructure.Persistence.Migrations;

/// <summary>
/// Adds a database backstop for the balanced-journal invariant. The trigger is
/// deferred so a journal's debit and credit rows may be written in one local
/// transaction without an invalid intermediate state being rejected.
/// </summary>
[DbContext(typeof(AppDbContext))]
[Migration("20260817123000_AddLedgerBalanceConstraint")]
public partial class AddLedgerBalanceConstraint : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION enforce_ledger_journal_balance()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $$
            DECLARE
                affected_journal_id uuid := COALESCE(NEW.journal_id, OLD.journal_id);
                debit_total bigint;
                credit_total bigint;
            BEGIN
                -- A journal being deleted in the same transaction no longer needs a balance check.
                IF NOT EXISTS (SELECT 1 FROM ledger_journals WHERE id = affected_journal_id) THEN
                    RETURN NULL;
                END IF;

                SELECT
                    COALESCE(SUM(CASE WHEN side = 'Debit' THEN amount_minor ELSE 0 END), 0),
                    COALESCE(SUM(CASE WHEN side = 'Credit' THEN amount_minor ELSE 0 END), 0)
                INTO debit_total, credit_total
                FROM ledger_entries
                WHERE journal_id = affected_journal_id;

                IF debit_total <= 0 OR debit_total <> credit_total THEN
                    RAISE EXCEPTION 'Ledger journal % is not balanced', affected_journal_id
                        USING ERRCODE = 'check_violation';
                END IF;

                RETURN NULL;
            END;
            $$;

            CREATE CONSTRAINT TRIGGER trg_ledger_entries_balanced
            AFTER INSERT OR UPDATE OR DELETE ON ledger_entries
            DEFERRABLE INITIALLY DEFERRED
            FOR EACH ROW
            EXECUTE FUNCTION enforce_ledger_journal_balance();
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DROP TRIGGER IF EXISTS trg_ledger_entries_balanced ON ledger_entries;
            DROP FUNCTION IF EXISTS enforce_ledger_journal_balance();
            """);
    }
}
