using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fridge_Chef.Data.Migrations
{
    /// <summary>
    /// The site connects as the table owner, which RLS doesn't restrict. Turning RLS on with no policies
    /// locks Supabase's public API roles (anon, authenticated) out of every table.
    /// New tables need the same: add ENABLE ROW LEVEL SECURITY in their migration.
    /// </summary>
    public partial class EnableRowLevelSecurity : Migration
    {
        private const string ForEachTable =
            "DO $$ DECLARE t record; BEGIN " +
            "FOR t IN SELECT tablename FROM pg_tables WHERE schemaname = 'public' AND tableowner = current_user LOOP " +
            "EXECUTE format('ALTER TABLE public.%I {0} ROW LEVEL SECURITY', t.tablename); " +
            "END LOOP; END $$;";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql(string.Format(ForEachTable, "ENABLE"));

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql(string.Format(ForEachTable, "DISABLE"));
    }
}
