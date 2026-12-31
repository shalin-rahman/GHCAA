"""Back up the PostgreSQL database, and prove that a backup can be restored.

    python scripts/db_backup.py backup --out D:/ghcaa-backups --keep 30
    python scripts/db_backup.py drill D:/ghcaa-backups/GHCAADB_v2-20270101-020000.dump

The source comes from the standard PGHOST, PGPORT, PGDATABASE, PGUSER and PGPASSWORD
variables, so no password is typed on a command line. Without them it is the local
development database. A hosted database needs its direct address, not the pooled one.

`drill` restores into a new scratch database on this machine, compares the row count of
every table with the counts taken at the moment of the backup, and drops the scratch
database again. It never writes to an existing database. NFR-R2 asks for a daily backup
and a drill every quarter.

A dump holds personal data. Keep the folder outside the repository, on an encrypted disk.
"""
import argparse
import glob
import json
import os
import re
import shutil
import subprocess
import sys
import time
from datetime import datetime

import psycopg2
from psycopg2 import sql

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LOCAL = {"host": "localhost", "port": "5432", "user": "postgres", "password": "postgres"}


def source():
    env = os.environ
    return {"host": env.get("PGHOST", LOCAL["host"]), "port": env.get("PGPORT", LOCAL["port"]),
            "dbname": env.get("PGDATABASE", "GHCAADB_v2"), "user": env.get("PGUSER", LOCAL["user"]),
            "password": env.get("PGPASSWORD", LOCAL["password"])}


def local(dbname):
    """The drill's server. PGHOST is not read, so a drill cannot land on a hosted database."""
    return dict(LOCAL, dbname=dbname, password=os.environ.get("GHCAA_LOCAL_PGPASSWORD", LOCAL["password"]))


def tool(name):
    found = shutil.which(name)
    if found:
        return found
    installed = glob.glob("C:/Program Files/PostgreSQL/*/bin/%s.exe" % name)
    if not installed:
        sys.exit("%s not found. Install the PostgreSQL client tools." % name)
    return max(installed, key=lambda p: int(re.search(r"PostgreSQL[\\/](\d+)", p).group(1)))


def run(name, conn, *args):
    env = dict(os.environ, PGHOST=conn["host"], PGPORT=conn["port"], PGUSER=conn["user"],
               PGPASSWORD=conn["password"], PGDATABASE=conn["dbname"])
    done = subprocess.run([tool(name), *args], env=env, capture_output=True, text=True)
    if done.returncode:
        sys.exit("%s failed:\n%s" % (name, done.stderr.strip()))


def row_counts(cur):
    cur.execute("SELECT schemaname, tablename FROM pg_tables "
                "WHERE schemaname NOT IN ('pg_catalog', 'information_schema') ORDER BY 1, 2")
    counts = {}
    for schema, table in cur.fetchall():
        cur.execute(sql.SQL("SELECT count(*) FROM {}").format(sql.Identifier(schema, table)))
        counts["%s.%s" % (schema, table)] = cur.fetchone()[0]
    return counts


def differences(expected, actual):
    return ["%s: backup %s, restored %s" % (t, expected.get(t, "none"), actual.get(t, "none"))
            for t in sorted(set(expected) | set(actual)) if expected.get(t) != actual.get(t)]


def expired(dumps, keep):
    """The dumps past the newest `keep`. The names carry the time, so they sort by age."""
    return sorted(dumps, reverse=True)[keep:]


def own_dumps(paths, dbname):
    """Only this database's dumps. "app-*" would also match the dumps of "app-test"."""
    name = re.compile(re.escape(dbname) + r"-\d{8}-\d{6}\.dump")
    return [p for p in paths if name.fullmatch(os.path.basename(p))]


def inside_repo(path):
    path, root = os.path.realpath(path).lower(), os.path.realpath(ROOT).lower()
    return path == root or path.startswith(root + os.sep)


def backup(args):
    if inside_repo(args.out):
        sys.exit("The backup folder must be outside the repository.")
    os.makedirs(args.out, exist_ok=True)
    conn = source()
    stem = os.path.join(args.out, "%s-%s" % (conn["dbname"], datetime.now().strftime("%Y%m%d-%H%M%S")))
    db = psycopg2.connect(**conn)
    try:
        # The dump and the counts read the same snapshot, so a write in between cannot make them differ.
        db.set_session(isolation_level="REPEATABLE READ", readonly=True)
        cur = db.cursor()
        cur.execute("SELECT pg_export_snapshot()")
        snapshot = cur.fetchone()[0]
        run("pg_dump", conn, "--format=custom", "--no-owner", "--no-privileges",
            "--snapshot=" + snapshot, "--file=" + stem + ".partial")
        counts = row_counts(cur)
    except BaseException:
        # run() ends the program when pg_dump fails, and a half-written dump must not stay behind.
        if os.path.exists(stem + ".partial"):
            os.remove(stem + ".partial")
        raise
    finally:
        db.close()
    with open(stem + ".json", "w", encoding="utf-8") as fh:
        json.dump(counts, fh, indent=1)
    os.replace(stem + ".partial", stem + ".dump")
    dumps = glob.glob(os.path.join(glob.escape(args.out), "*.dump"))
    for old in expired(own_dumps(dumps, conn["dbname"]), args.keep):
        os.remove(old)
        if os.path.exists(old[:-5] + ".json"):
            os.remove(old[:-5] + ".json")
    print("%s.dump  %d tables, %d rows, %.1f MB" % (
        stem, len(counts), sum(counts.values()), os.path.getsize(stem + ".dump") / 1e6))


def drill(args):
    with open(os.path.splitext(args.dump)[0] + ".json", encoding="utf-8") as fh:
        expected = json.load(fh)
    scratch = "ghcaa_drill_" + datetime.now().strftime("%Y%m%d%H%M%S")
    admin = psycopg2.connect(**local("postgres"))
    admin.autocommit = True
    # Plain CREATE fails if the name exists, so an existing database is never written to.
    admin.cursor().execute(sql.SQL("CREATE DATABASE {} TEMPLATE template0").format(sql.Identifier(scratch)))
    try:
        started = time.time()
        run("pg_restore", local(scratch), "--no-owner", "--no-privileges", "--exit-on-error",
            "--dbname=" + scratch, args.dump)
        seconds = time.time() - started
        db = psycopg2.connect(**local(scratch))
        try:
            actual = row_counts(db.cursor())
        finally:
            db.close()
    finally:
        if args.keep_db:
            print("Kept " + scratch)
        else:
            admin.cursor().execute(sql.SQL("DROP DATABASE {}").format(sql.Identifier(scratch)))
        admin.close()
    wrong = differences(expected, actual)
    for line in wrong:
        print("  " + line)
    print("%s  %d tables, %d rows, restored in %.1f s" % (
        "FAILED" if wrong else "PASSED", len(actual), sum(actual.values()), seconds))
    return 1 if wrong else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    sub = ap.add_subparsers(dest="command", required=True)
    b = sub.add_parser("backup")
    b.add_argument("--out", required=True, help="folder for the dumps, outside the repository")
    b.add_argument("--keep", type=int, default=30, help="how many dumps to keep (default 30)")
    d = sub.add_parser("drill")
    d.add_argument("dump")
    d.add_argument("--keep-db", action="store_true", help="leave the scratch database for inspection")
    args = ap.parse_args()
    if args.command == "backup":
        if args.keep < 1:
            ap.error("--keep must be 1 or more")
        return backup(args)
    return drill(args)


if __name__ == "__main__":
    sys.exit(main())
