import argparse
import os

import pytest

import db_backup as b


def test_differences_names_changed_missing_and_extra_tables():
    assert b.differences({"a": 1, "b": 2, "c": 3}, {"a": 1, "b": 1, "d": 4}) == [
        "b: backup 2, restored 1", "c: backup 3, restored none", "d: backup none, restored 4"]
    assert b.differences({"a": 1}, {"a": 1}) == []


def test_expired_keeps_the_newest():
    names = ["db-20270101-020000.dump", "db-20270103-020000.dump", "db-20270102-020000.dump"]
    assert b.expired(names, 2) == ["db-20270101-020000.dump"]
    assert b.expired(names, 5) == []


def test_own_dumps_leaves_another_database_alone():
    names = ["out/app-20270101-020000.dump", "out/app-test-20270101-020000.dump", "out/app-old.dump"]
    assert b.own_dumps(names, "app") == ["out/app-20270101-020000.dump"]


def test_a_failed_dump_leaves_no_partial_file(monkeypatch, tmp_path):
    class Db:
        def set_session(self, **kwargs): pass
        def cursor(self): return self
        def execute(self, query): pass
        def fetchone(self): return ["snapshot"]
        def close(self): pass

    def fail(name, conn, *args):
        target = next(a for a in args if a.startswith("--file="))[len("--file="):]
        open(target, "w").close()
        raise SystemExit("pg_dump failed")

    monkeypatch.setattr(b.psycopg2, "connect", lambda **kwargs: Db())
    monkeypatch.setattr(b, "run", fail)
    with pytest.raises(SystemExit):
        b.backup(argparse.Namespace(out=str(tmp_path), keep=3))
    assert os.listdir(tmp_path) == []


def test_inside_repo():
    assert b.inside_repo(os.path.join(b.ROOT, "docs"))
    assert b.inside_repo(b.ROOT)
    assert not b.inside_repo(b.ROOT + "-backups")


def test_a_drill_never_reads_the_hosted_address(monkeypatch):
    monkeypatch.setenv("PGHOST", "db.example.org")
    assert b.source()["host"] == "db.example.org"
    assert b.local("x")["host"] == "localhost"
