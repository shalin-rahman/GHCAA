# Operator recovery runbook

What to do when the platform has lost data, or a deploy's migration step has failed. Written against
what this repo actually documents about the Render + Neon deployment (see `RENDER_DEPLOYMENT.md`) —
it does not assume any backup or restore capability that isn't recorded somewhere in this repo.

## Before anything else

Check `docs/adr/0002-migrations-apply-automatically-at-startup.md` and
`docs/ARCHITECTURE.md` §5 for how the schema gets applied. Both incidents below trace back to that
mechanism.

## Scenario 1 — a deploy's migration step failed

`MigrationBootstrapper.EnsureMigratedAsync` runs at every boot, called from
`GHCAA.API/Extensions/DatabaseBootstrapperExtensions.cs`. If it throws, the app logs the exception as
**critical** and refuses to start. The new deploy never goes Live, so the code that needs the new
schema never serves traffic. (Before 2026-09-09 it fell back to `EnsureCreated()` and kept running on
a stale schema. Older notes may still describe that.)

Steps:

1. **Check the Render service logs** for the deploy that just went out. Look for the log line
   `"Migration bootstrap failed; refusing to start with an unverified schema."` and the exception
   logged with it. The exception is the real cause.
2. **Do not roll the code back yet** if the exception names a real schema problem (a column type
   change conflicting with existing data, a unique constraint violated by existing rows, etc.) — the
   next deploy will hit the same failure until the migration itself is fixed.
3. **Apply the migration manually** with the production connection string, from a machine that has
   the .NET SDK and this repo checked out at the failing commit:
   ```
   dotnet ef database update --project GHCAA.Infrastructure --startup-project GHCAA.API --connection "<DATABASE_URL>"
   ```
   Get `<DATABASE_URL>` from the Render service's Environment tab or the Neon console. Do not commit
   it to a file; `docs/deploy_connection.txt` did that once (see `RENDER_DEPLOYMENT.md` Step 7, security
   cleanup). Take a Neon branch of the database first so the manual run has something to go back to.
4. **Confirm** with `dotnet ef migrations list` against the same connection string that every
   migration through the one expected now shows as applied.
5. Redeploy, or restart the service, so the next boot finds nothing pending and starts.

Rolling back a migration can lose data. Rolling back `20261004190943_AddReturningOfficerFlag` and
`20261004194309_AddCountExecutor` drops the columns they added, and whatever those columns held is gone.
`20261005144927_AddApprovalOpenKey` adds a unique index on `ElectionApproval.OpenKey`, so two open requests
for the same step cannot both be stored. Back up the database before any `dotnet ef database update <earlier migration>`.

If the failure is something `MigrationBootstrapper`'s baselining logic can't resolve on its own — for
instance a genuinely conflicting schema change, not a legacy-`EnsureCreated()` baseline mismatch —
this needs a human decision about the migration itself, not another automated retry.

## Scenario 2 — data loss (a table, or the whole database, is gone or corrupted)

The database is Neon Postgres (see `RENDER_DEPLOYMENT.md`). `scripts/db_backup.py` takes a dump of it
and tests that the dump restores. **No daily run is scheduled yet**, so the newest dump is only as
fresh as the last time someone ran the script. Setting the schedule is the owner's step. Neon may also
keep its own history, depending on the plan; check the Neon console.

### Take a backup

Set `PGHOST`, `PGPORT`, `PGDATABASE`, `PGUSER` and `PGPASSWORD` to the direct address of the Neon
database, not the pooled one, then run:

    python scripts/db_backup.py backup --out D:/ghcaa-backups --keep 30

It writes a dump and a file of row counts, and keeps the newest 30. A dump holds personal data, so keep
the folder outside the repo on an encrypted disk. For a daily backup, run the same command from Windows
Task Scheduler or cron.

### Test a backup

    python scripts/db_backup.py drill D:/ghcaa-backups/<file>.dump

It restores the dump into a scratch database on this machine, compares the row count of every table and
drops the scratch database. Do this once a quarter and add a row here.

| Date | Source | Tables | Rows | Restore time | Result |
|---|---|---|---|---|---|
| 31-12-2026 | Local development database | 95 | 7,811 | 1.9 s | Passed |

### Restore after a real loss

1. Stop the API so nothing writes during the restore.
2. Run `drill` on the newest dump to be sure it is good.
3. Create a new, empty Neon database. Do not restore over the damaged one; it may still hold rows worth
   keeping.
4. Run `pg_restore --no-owner --no-privileges --exit-on-error -d <new database> <file>.dump`.
5. Point the connection string on Render at the new database and start the API. Startup applies any
   migration newer than the dump.
6. Tell members what was lost between the dump and the failure.

What can be recovered without a database backup:

- **Schema** — rebuilt from scratch by `MigrationBootstrapper` (which calls `EnsureCreated()` on an
  empty database) on the next boot. No manual step; see Scenario 1's mechanism.
- **Seed data that ships in the migrations or `Data/Seed/*.json`** — the constitution
  (`ConstitutionSeeder.SyncAsync`, runs at every boot), the organization config defaults
  (the OrgConfig seed step in `DatabaseBootstrapperExtensions.cs`), and the baked-in alumni seed rows described in
  `docs/TODO.md` item 82.16 (Work Package 82.31) all re-populate on a fresh database because they run
  from code, not from a database backup.
- **The protected super-admin list** — comes back from `appsettings.json` on next boot
  (`ProtectedSuperAdminSeeder`, see `docs/adr/0003-protected-super-admin-list.md`), not from a
  database row.

What cannot be recovered without a dump:

- Every member record, financial ledger entry, governance vote, gallery upload row, forum post, and
  anything else a person entered through the running application since the schema was last empty.

If there is no usable dump, rebuild the empty schema as in Scenario 1 (a failed migration), and accept
that the data entered through the application is gone.

## Scenario 3 — uploaded files (photos, documents) are gone

Where uploads live depends on `FileStorage__Provider`. With `S3`, they sit in the bucket named by
`FileStorage__S3__BucketName` (`ghcaa-storage` on preprod) and survive a redeploy. With it unset
(`Local`), they sit in `wwwroot/uploads` on the container's disk, which Render wipes on every
redeploy and restart.

When every photo shows the placeholder after a deploy:

1. Open `<origin>/health`. If `FileStorage` is `Unhealthy` or `Error`, the app cannot reach the
   bucket. Check the `FileStorage__*` and `AWS_*` variables on Render against
   `DEPLOYMENT_CHECKLIST.md` section 1, Render variables.
2. If `FileStorage` is `Healthy` but files are missing, list the bucket with the AWS CLI
   (`aws s3 ls s3://<bucket>/uploads/ --recursive --endpoint-url <endpoint>`) and compare with the
   paths the database holds.
3. If the provider was `Local` during the lost period, files uploaded then are gone. Nothing in
   this repo backs them up, and the member or admin has to upload them again.

The bucket itself has no backup set up from this repo. If the storage provider offers versioning
or snapshots, record the steps here once they are turned on.
