using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Text.RegularExpressions;

namespace GHCAA.Infrastructure.Data
{
    // Applies pending EF Core migrations at startup. Preprod/production originally built their
    // schema via Database.EnsureCreated() (schema-from-model, no __EFMigrationsHistory table), so
    // every migration added since the first successful boot was silently never applied — the
    // no-op check only asks "do any tables exist", not "does the schema match the model". On a
    // database with no history table yet, this walks every migration in order and tries to apply
    // it for real: if Postgres reports the object it creates already exists, that migration's
    // effect predates migration tracking, so it's marked applied without re-running it; any other
    // failure is a genuine blocker and aborts. This replaces an earlier version that assumed only
    // the single newest migration could be pending — wrong whenever more than one migration had
    // landed since the database was first provisioned, which silently left older migrations'
    // columns/tables missing (e.g. the SiteContents table and the Jobs/Gallery approval-workflow
    // columns behind the 2026-08-27 /api/jobs and /api/gallery 500s).
    public static class MigrationBootstrapper
    {
        // A migration that waits on a lock held by another session fails after this long instead of
        // blocking the boot, so the host sees an error in the log and not a port-scan timeout.
        private const string MigrationLockTimeout = "120s";
        private const int MigrationCommandTimeoutSeconds = 600;

        public static async Task EnsureMigratedAsync(ApplicationDbContext ctx, ILogger logger)
        {
            if (!ctx.Database.IsNpgsql() || !await ctx.Database.CanConnectAsync())
            {
                await EnsureMigratedCoreAsync(ctx, logger);
                return;
            }

            // One open connection, so the session setting covers every statement below.
            await ctx.Database.OpenConnectionAsync();
            ctx.Database.SetCommandTimeout(MigrationCommandTimeoutSeconds);
            try
            {
                await ctx.Database.ExecuteSqlRawAsync($"SET lock_timeout = '{MigrationLockTimeout}'");
                await EnsureMigratedCoreAsync(ctx, logger);
            }
            finally
            {
                try { await ctx.Database.ExecuteSqlRawAsync("RESET lock_timeout"); }
                catch (Exception ex) { logger.LogWarning(ex, "Could not reset lock_timeout after migration."); }
                ctx.Database.SetCommandTimeout((int?)null);
                await ctx.Database.CloseConnectionAsync();
            }
        }

        private static async Task EnsureMigratedCoreAsync(ApplicationDbContext ctx, ILogger logger)
        {
            if (!await ctx.Database.CanConnectAsync())
            {
                return;
            }

            var allMigrations = ctx.Database.GetMigrations().ToList();
            if (allMigrations.Count == 0)
            {
                return;
            }

            var applied = (await ctx.Database.GetAppliedMigrationsAsync()).ToHashSet();
            if (applied.Count == 0)
            {
                // EnsureCreatedAsync returns true only if it just built a brand-new database
                // (schema-from-current-model); false means tables already existed — a legacy
                // database from an earlier EnsureCreated() boot, predating migration tracking.
                var created = await ctx.Database.EnsureCreatedAsync();
                if (created)
                {
                    var historyRepository = ctx.GetService<IHistoryRepository>();
                    await ctx.Database.ExecuteSqlRawAsync(historyRepository.GetCreateIfNotExistsScript());
                    foreach (var id in allMigrations)
                    {
                        await ctx.Database.ExecuteSqlRawAsync(historyRepository.GetInsertScript(new HistoryRow(id, "9.0.0")));
                    }

                    logger.LogWarning(
                        "Migration history baselined (fresh database): {BaselineCount} migration(s) marked applied.",
                        allMigrations.Count);
                    return;
                }

                await BaselineLegacyDatabaseAsync(ctx, logger, allMigrations);
            }

            await RestoreWronglyRemovedHistoryRowsAsync(ctx, logger, allMigrations, applied);
            await SelfHealFalselyBaselinedMigrationsAsync(ctx, logger, applied);
            await ctx.Database.MigrateAsync();
            await RepairMissingColumnsAsync(ctx, logger);
            await WarnIfLiveElectionIndexMissingAsync(ctx, logger);
        }

        // 37.14e. AddBallotOrderAndTestElection skips IX_Elections_ECPeriodId_Live when two live
        // elections already share a period, and Postgres only prints that once in the migration
        // output. Without the index, two admins who create at the same moment can both succeed.
        // Say so on every boot and name the rows, so someone archives one and recreates the index.
        // Nothing is changed here: which election to archive is a human decision.
        private static async Task WarnIfLiveElectionIndexMissingAsync(ApplicationDbContext ctx, ILogger logger)
        {
            if (!ctx.Database.IsNpgsql())
            {
                return;
            }

            var exists = await ctx.Database.SqlQueryRaw<int>(
                "SELECT 1 AS \"Value\" FROM pg_indexes WHERE schemaname = current_schema() AND indexname = {0}",
                GHCAA.Domain.Constants.Elections.LiveIndexName).AnyAsync();
            if (exists)
            {
                return;
            }

            var clashes = await LiveElectionsSharingAPeriodAsync(ctx);
            logger.LogWarning(
                "Index {Index} is missing, so one live election per EC period is not enforced by the database. Live elections sharing a period: {Clashes}. Archive all but one per period, then run: CREATE UNIQUE INDEX \"{Index}\" ON \"Elections\" (\"ECPeriodId\") WHERE \"Phase\" <> {Archived} AND NOT \"IsTest\";",
                GHCAA.Domain.Constants.Elections.LiveIndexName,
                clashes.Count == 0 ? "none" : string.Join("; ", clashes.Select(c => $"period {c.ECPeriodId}: election {c.Id} \"{c.Title}\"")),
                GHCAA.Domain.Constants.Elections.LiveIndexName,
                (int)GHCAA.Domain.Enums.ElectionPhase.Archived);
        }

        // The rows the live-election index would reject: more than one non-archived, non-test
        // election in the same EC period. Plain LINQ so it can be tested on SQLite.
        public static async Task<List<(int Id, string Title, int ECPeriodId)>> LiveElectionsSharingAPeriodAsync(ApplicationDbContext ctx)
        {
            var live = ctx.Elections.IgnoreQueryFilters().AsNoTracking()
                .Where(e => e.Phase != GHCAA.Domain.Enums.ElectionPhase.Archived && !e.IsTest);
            var periods = live.GroupBy(e => e.ECPeriodId).Where(g => g.Count() > 1).Select(g => g.Key);
            var rows = await live.Where(e => periods.Contains(e.ECPeriodId))
                .OrderBy(e => e.ECPeriodId).ThenBy(e => e.Id)
                .Select(e => new { e.Id, e.Title, e.ECPeriodId })
                .ToListAsync();
            return rows.Select(r => (r.Id, r.Title, r.ECPeriodId)).ToList();
        }

        // The self-heal above only catches migrations of one risky shape. Preprod still ended up with
        // model columns that no table had (2026-09-30: /api/networking/search and
        // /api/pending/me/summary failing with errorMissingColumn), and the history table said every
        // migration was applied. So after migrating, compare the model with the live schema and add
        // what is missing, the way EF's AddColumn would. A column that a migration renamed is renamed
        // from its old name instead, so its data is kept. Postgres only: the lookup reads
        // information_schema through current_schema().
        private static async Task RepairMissingColumnsAsync(ApplicationDbContext ctx, ILogger logger)
        {
            if (!ctx.Database.IsNpgsql())
            {
                return;
            }

            var live = (await ctx.Database.SqlQueryRaw<LiveColumn>(
                    "SELECT table_name AS \"Table\", column_name AS \"Column\" FROM information_schema.columns WHERE table_schema = current_schema()")
                .ToListAsync()).Select(c => (c.Table, c.Column)).ToHashSet();
            var liveTables = live.Select(c => c.Table).ToHashSet(StringComparer.Ordinal);

            // Built only when something is missing, so a healthy boot doesn't instantiate every migration.
            List<RenameColumnOperation>? renames = null;

            var model = ctx.GetService<IDesignTimeModel>().Model.GetRelationalModel();
            foreach (var table in model.Tables.Where(t => t.Schema is null && !t.IsExcludedFromMigrations && liveTables.Contains(t.Name)))
            {
                foreach (var column in table.Columns.Where(c => !live.Contains((table.Name, c.Name))))
                {
                    renames ??= LoadRenames(ctx);
                    // Only rename when the old name is no longer mapped by the model. Otherwise the old
                    // name was re-added later as a different column, and renaming it would move that
                    // column's data.
                    var oldName = renames.LastOrDefault(r => r.Table == table.Name && r.NewName == column.Name)?.Name;
                    var canRename = oldName is not null
                        && live.Contains((table.Name, oldName))
                        && table.Columns.All(c => c.Name != oldName);

                    string? sql = canRename
                        ? $"ALTER TABLE \"{table.Name}\" RENAME COLUMN \"{oldName}\" TO \"{column.Name}\""
                        : IsGenerated(column)
                            ? null
                            : BuildAddColumnSql(table.Name, column.Name, column.StoreType, column.IsNullable, DefaultSqlFor(column));

                    if (sql is null)
                    {
                        logger.LogError(
                            "Column {Table}.{Column} ({StoreType}) is missing and cannot be added safely at startup; add it by hand.",
                            table.Name, column.Name, column.StoreType);
                        continue;
                    }

                    // Best effort: one failed repair is logged and the API still starts, as it did
                    // before this check existed.
                    try
                    {
                        await ctx.Database.ExecuteSqlRawAsync(sql);
                        logger.LogWarning("Column {Table}.{Column} was missing from the live schema; repaired with: {Sql}",
                            table.Name, column.Name, sql);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Repair of missing column {Table}.{Column} failed: {Sql}", table.Name, column.Name, sql);
                    }
                }
            }
        }

        private sealed record LiveColumn(string Table, string Column);

        private static List<RenameColumnOperation> LoadRenames(ApplicationDbContext ctx)
        {
            var migrationsAssembly = ctx.GetService<IMigrationsAssembly>();
            var provider = ctx.Database.ProviderName!;
            return migrationsAssembly.Migrations.Values
                .SelectMany(t => migrationsAssembly.CreateMigration(t, provider).UpOperations.OfType<RenameColumnOperation>())
                .ToList();
        }

        // Identity and computed columns need a sequence or an expression, not a zero default.
        private static bool IsGenerated(IColumn column) =>
            column.ComputedColumnSql is not null
            || (column.DefaultValueSql is null && column.DefaultValue is null
                && column.PropertyMappings.Any(m => m.Property.ValueGenerated != ValueGenerated.Never));

        private static string? DefaultSqlFor(IColumn column)
        {
            if (column.DefaultValueSql is not null) return column.DefaultValueSql;
            if (column.DefaultValue is null) return null;
            return column.StoreTypeMapping.GenerateSqlLiteral(column.DefaultValue);
        }

        // A NOT NULL column added to a table that already has rows needs a default. This uses the
        // CLR default EF itself writes into AddColumn (false, 0, '' and so on). Returns null for a
        // store type with no obvious zero value, so the caller logs it rather than guessing.
        internal static string? BuildAddColumnSql(string table, string column, string storeType, bool nullable, string? defaultSql)
        {
            var sql = $"ALTER TABLE \"{table}\" ADD COLUMN IF NOT EXISTS \"{column}\" {storeType}";
            if (nullable)
            {
                return defaultSql is null ? sql : $"{sql} DEFAULT {defaultSql}";
            }

            var fallback = defaultSql ?? ZeroValueFor(storeType);
            return fallback is null ? null : $"{sql} NOT NULL DEFAULT {fallback}";
        }

        private static string? ZeroValueFor(string storeType)
        {
            var t = storeType.ToLowerInvariant();
            if (t == "boolean") return "FALSE";
            if (t is "integer" or "smallint" or "bigint" or "real" or "double precision" || t.StartsWith("numeric")) return "0";
            if (t == "text" || t.StartsWith("character varying") || t.StartsWith("varchar")) return "''";
            if (t == "timestamp with time zone") return "'0001-01-01 00:00:00+00'";
            if (t.StartsWith("timestamp") || t == "date") return "'0001-01-01 00:00:00'";
            if (t == "uuid") return "'00000000-0000-0000-0000-000000000000'";
            return null;
        }

        // ctx.Database.MigrateAsync() below trusts __EFMigrationsHistory and will never revisit a
        // migration recorded there — including one whose "already applied" row is a false positive.
        // That happens when a migration mixes schema changes (AddColumn/CreateTable) with a data-seed
        // op (InsertData/UpdateData/DeleteData) in the same transaction: EF runs a migration's Up()
        // operations as one transaction, so if the seed op collides (duplicate key/etc.), Postgres
        // rolls back the DDL right along with it — but IsAlreadyExists() below still matches the
        // collision and baselines the whole migration as applied. See
        // AddApprovalWorkflowToGalleryAndJobs / 2026-08-27's /api/jobs, /api/gallery and /api/events
        // 500s for the incident this generalizes from (that migration's seed insert is now guarded
        // against colliding, but this check covers every migration with the same risky shape, present
        // or future, not just that one). For each migration marked applied that mixes a schema op with
        // a data op, verify its AddColumn/CreateTable targets actually exist; if any are missing,
        // drop that migration's history row so the MigrateAsync call below reapplies it for real.
        // Raw-SQL migrations (the house style since the idempotency pass — CREATE ... IF NOT EXISTS,
        // ON CONFLICT DO NOTHING, etc.) show up as a single opaque SqlOperation, not typed
        // AddColumn/CreateTable/InsertData ops — so the type-based risky-shape check below can't see
        // them at all. Pull CREATE TABLE / ADD COLUMN targets out of the raw SQL text with a regex
        // instead so those migrations are still covered.
        private static readonly Regex CreateTableRegex = new(
            @"CREATE\s+TABLE\s+(?:IF\s+NOT\s+EXISTS\s+)?""?(?<table>[A-Za-z_][A-Za-z0-9_]*)""?",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex AddColumnRegex = new(
            @"ALTER\s+TABLE\s+""?(?<table>[A-Za-z_][A-Za-z0-9_]*)""?\s+ADD\s+COLUMN\s+(?:IF\s+NOT\s+EXISTS\s+)?""?(?<column>[A-Za-z_][A-Za-z0-9_]*)""?",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static async Task SelfHealFalselyBaselinedMigrationsAsync(ApplicationDbContext ctx, ILogger logger, HashSet<string> applied)
        {
            var migrationsAssembly = ctx.GetService<IMigrationsAssembly>();
            var activeProvider = ctx.Database.ProviderName!;
            var modelColumns = ModelColumns(ctx);

            foreach (var migrationId in applied)
            {
                // InitialBaseline is a full-schema snapshot. A legacy database can contain most
                // of its tables while still missing a few, so replaying it recreates the collision
                // that caused the false baseline. Repair migrations handle those gaps incrementally.
                if (migrationId.EndsWith("_InitialBaseline", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!migrationsAssembly.Migrations.TryGetValue(migrationId, out var migrationType))
                {
                    continue;
                }

                var operations = migrationsAssembly.CreateMigration(migrationType, activeProvider).UpOperations;

                // Typed-op migrations only count as risky when a schema op is mixed with a data op —
                // preserves the original scope for those. Raw-SQL targets found via regex are always
                // checked, since we can't tell whether the surrounding SqlOperation also seeds data.
                var hasTypedSchemaOp = operations.Any(op => op is AddColumnOperation or CreateTableOperation);
                var hasTypedDataOp = operations.Any(op => op is InsertDataOperation or UpdateDataOperation or DeleteDataOperation);
                var hasSqlOp = operations.Any(op => op is SqlOperation);
                if (!hasSqlOp && (!hasTypedSchemaOp || !hasTypedDataOp))
                {
                    continue;
                }

                var targets = StillMappedTargets(operations, modelColumns);
                foreach (var (table, column) in targets)
                {
                    if (!await TargetExistsAsync(ctx, table, column))
                    {
                        var missing = column is null ? table : $"{table}.{column}";

                        // Replaying a migration whose other tables exist fails with 42P07 and stops
                        // startup, which is worse than the missing object. Leave those for a person.
                        var createsAnExistingTable = false;
                        foreach (var (otherTable, _) in targets.Where(t => t.Column is null && t.Table != table))
                        {
                            if (await TargetExistsAsync(ctx, otherTable, null))
                            {
                                createsAnExistingTable = true;
                                break;
                            }
                        }

                        if (createsAnExistingTable)
                        {
                            logger.LogError(
                                "Migration {MigrationId} is recorded as applied but {Table} is missing. Other tables it creates exist, so it cannot be replayed; fix this by hand.",
                                migrationId, missing);
                            break;
                        }

                        await ctx.Database.ExecuteSqlInterpolatedAsync(
                            $"DELETE FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" = {migrationId}");
                        logger.LogWarning(
                            "Migration {MigrationId} was recorded as applied but {Table} is missing — history row removed so it will reapply.",
                            migrationId, missing);
                        break;
                    }
                }
            }
        }

        // Until 2026-10-02 self-heal also checked tables that a later migration dropped on purpose.
        // ElectionAppointments drops ElectionOfficers, which AddElectionEngine created, so every boot
        // removed AddElectionEngine's history row and MigrateAsync then failed with 42P07 on
        // "Elections" (preprod crash loop, 2026-10-01). A migration that is not applied while a newer
        // one is is almost always such a removed row. Put the row back when every table and column it
        // creates that the model still maps is there, and at least one of those is a table. Columns
        // alone are not enough: RepairMissingColumnsAsync adds model columns itself, so a late-merged
        // migration that only adds columns could look applied when its other steps never ran.
        private static async Task RestoreWronglyRemovedHistoryRowsAsync(
            ApplicationDbContext ctx, ILogger logger, List<string> allMigrations, HashSet<string> applied)
        {
            if (!ctx.Database.IsNpgsql())
            {
                return;
            }

            var gap = HistoryGap(allMigrations, applied);
            if (gap.Count == 0)
            {
                return;
            }

            var migrationsAssembly = ctx.GetService<IMigrationsAssembly>();
            var activeProvider = ctx.Database.ProviderName!;
            var modelColumns = ModelColumns(ctx);

            foreach (var migrationId in gap)
            {
                // Newer migrations are applied, so the baseline schema is there. Replaying it would fail
                // on its first CREATE TABLE.
                if (migrationId.EndsWith("_InitialBaseline", StringComparison.Ordinal))
                {
                    await InsertHistoryRowAsync(ctx, logger, migrationId, applied);
                    continue;
                }

                if (!migrationsAssembly.Migrations.TryGetValue(migrationId, out var migrationType))
                {
                    continue;
                }

                var operations = migrationsAssembly.CreateMigration(migrationType, activeProvider).UpOperations;
                var targets = StillMappedTargets(operations, modelColumns);
                if (!targets.Any(t => t.Column is null))
                {
                    logger.LogWarning(
                        "Migration {MigrationId} is older than applied migrations but not applied itself. It creates no table to check, so it is left to run.",
                        migrationId);
                    continue;
                }

                var allPresent = true;
                foreach (var (table, column) in targets)
                {
                    if (!await TargetExistsAsync(ctx, table, column))
                    {
                        allPresent = false;
                        break;
                    }
                }

                if (!allPresent)
                {
                    continue;
                }

                await InsertHistoryRowAsync(ctx, logger, migrationId, applied);
            }
        }

        private static async Task InsertHistoryRowAsync(ApplicationDbContext ctx, ILogger logger, string migrationId, HashSet<string> applied)
        {
            var historyRepository = ctx.GetService<IHistoryRepository>();
            try
            {
                await ctx.Database.ExecuteSqlRawAsync(historyRepository.GetInsertScript(new HistoryRow(migrationId, "9.0.0")));
                logger.LogWarning(
                    "Migration {MigrationId} was missing from the history but its tables are present; history row restored.",
                    migrationId);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                // Another instance booting at the same time restored it first.
            }

            applied.Add(migrationId);
        }

        // Migrations older than the newest applied one that are not applied themselves.
        public static List<string> HistoryGap(IReadOnlyList<string> allMigrations, IReadOnlySet<string> applied)
        {
            var newest = -1;
            for (var i = 0; i < allMigrations.Count; i++)
            {
                if (applied.Contains(allMigrations[i])) newest = i;
            }

            return allMigrations.Take(Math.Max(newest, 0)).Where(id => !applied.Contains(id)).ToList();
        }

        // Table name to column names, for every table the current model maps.
        private static Dictionary<string, HashSet<string>> ModelColumns(ApplicationDbContext ctx) =>
            ctx.GetService<IDesignTimeModel>().Model.GetRelationalModel().Tables
                .Where(t => t.Schema is null && !t.IsExcludedFromMigrations)
                .ToDictionary(t => t.Name, t => t.Columns.Select(c => c.Name).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);

        // The CREATE TABLE and ADD COLUMN targets of a migration, keeping only those the model still
        // maps. A table or column a later migration dropped or renamed is meant to be missing, and so
        // are the scratch tables a raw-SQL migration creates and drops again (BallotsCopy and so on).
        public static List<(string Table, string? Column)> StillMappedTargets(
            IEnumerable<MigrationOperation> operations, IReadOnlyDictionary<string, HashSet<string>> modelColumns)
        {
            var targets = new List<(string Table, string? Column)>();
            foreach (var op in operations)
            {
                switch (op)
                {
                    case AddColumnOperation addColumn:
                        targets.Add((addColumn.Table, addColumn.Name));
                        break;
                    case CreateTableOperation createTable:
                        targets.Add((createTable.Name, null));
                        break;
                    case SqlOperation sqlOp when sqlOp.Sql is not null:
                        foreach (Match m in CreateTableRegex.Matches(sqlOp.Sql))
                            targets.Add((m.Groups["table"].Value, null));
                        foreach (Match m in AddColumnRegex.Matches(sqlOp.Sql))
                            targets.Add((m.Groups["table"].Value, m.Groups["column"].Value));
                        break;
                }
            }

            return targets
                .Where(t => modelColumns.TryGetValue(t.Table, out var columns) && (t.Column is null || columns.Contains(t.Column)))
                .Distinct()
                .ToList();
        }

        private static Task<bool> TargetExistsAsync(ApplicationDbContext ctx, string table, string? column) =>
            column is null
                ? ctx.Database.SqlQueryRaw<int>(
                    "SELECT 1 AS \"Value\" FROM information_schema.tables WHERE table_schema = current_schema() AND table_name = {0}", table).AnyAsync()
                : ctx.Database.SqlQueryRaw<int>(
                    "SELECT 1 AS \"Value\" FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = {0} AND column_name = {1}", table, column).AnyAsync();

        // Legacy database: tables already exist but no migration was ever recorded as applied.
        // Attempt each migration in order via the real migrator; a "such object already exists"
        // error from Postgres means that migration's effect predates tracking, so record it as
        // applied and move on. Any other error is genuine and stops the run — it needs a human.
        private static async Task BaselineLegacyDatabaseAsync(ApplicationDbContext ctx, ILogger logger, List<string> allMigrations)
        {
            var migrator = ctx.GetService<IMigrator>();
            var historyRepository = ctx.GetService<IHistoryRepository>();
            await ctx.Database.ExecuteSqlRawAsync(historyRepository.GetCreateIfNotExistsScript());

            int baselined = 0, applied = 0;
            foreach (var id in allMigrations)
            {
                if (id.EndsWith("_InitialBaseline", StringComparison.Ordinal))
                {
                    await ctx.Database.ExecuteSqlRawAsync(
                        historyRepository.GetInsertScript(new HistoryRow(id, "9.0.0")));
                    baselined++;
                    continue;
                }

                try
                {
                    await migrator.MigrateAsync(id);
                    applied++;
                }
                catch (Exception ex) when (IsAlreadyExists(ex))
                {
                    // Per-migration detail (not just the aggregate count below) is exactly the
                    // diagnostic this class of incident needs — a 23505 unique-violation baseline is
                    // the specific shape that has previously masked a rolled-back DDL change.
                    var sqlState = ex is PostgresException pg ? pg.SqlState
                        : ex.InnerException is PostgresException innerPg ? innerPg.SqlState : "unknown";
                    logger.LogInformation(
                        "Migration {MigrationId} baselined without running (SqlState {SqlState}): effect already exists.",
                        id, sqlState);
                    await ctx.Database.ExecuteSqlRawAsync(historyRepository.GetInsertScript(new HistoryRow(id, "9.0.0")));
                    baselined++;
                }
            }

            logger.LogWarning(
                "Migration history baselined (legacy EnsureCreated database): {BaselineCount} migration(s) marked applied without running, {AppliedCount} applied for real.",
                baselined,
                applied);
        }

        private static bool IsAlreadyExists(Exception ex)
        {
            for (var e = ex; e != null; e = e.InnerException)
            {
                if (e is PostgresException pg && pg.SqlState is "42P07" or "42701" or "42P06" or "42710" or "23505")
                {
                    return true;
                }
            }
            return false;
        }
    }
}
