# Chapter 10 — Deployment and Operations

This chapter covers how the platform is released and run, and whether the Association could keep it
running after the project ends. Section 10.6, on cost and handover, carries the evidence for RQ2.

## 10.1 Deployment Architecture, Environments and Containers

The platform runs as one container on Render. The web client is built first and copied into the
API's static folder, so one process serves both the pages and the data. The database is PostgreSQL
hosted by Neon, and uploaded files go to an S3 bucket. The mobile client is built by its own
workflow, which tests it, produces the Android package and can upload it to the internal test track
of the Play Store.

The system runs in three places. A developer machine uses a local PostgreSQL database and starts
with one script. The shared environment, called preprod, uses the hosted services just named. Each
pull request also gets its own branch of the Neon database, which expires after fourteen days.

The image is built in stages, one for the web client, one for the API and a small one that runs the
result. The Node base image is pinned by digest; the two .NET images are named by version tag, so a
later rebuild may start from a newer patch. The deployment is limited to one instance, because the
output cache and two configuration caches live in the memory of that process and a second instance
would serve stale answers. Section 6.10, which lists the architecture decisions, records this one.

## 10.2 Continuous Integration and Continuous Deployment

A change reaches preprod only through the pipeline, following the practice that every change takes
the same tested path to release [49].

### 10.2.1 Pipeline stages and the quality gates actually enforced

A push to the preprod branch starts the run. Three checks go first: backend formatting with the
authorisation catalogue, the web client's types, and the mobile client's static analysis. The three
test suites run next and the web client is built. The API and web client are then built together.
Only when all of these pass does the deploy job confirm that the database can be reached and ask
Render to build and start the new container.

Pull requests run the same jobs and are never deployed. The workflow for the main branches adds a
dependency audit, coverage reports, and a contract check that regenerates the API description and
fails if it differs from the committed one. The preprod workflow pins each third-party action to a
commit. The other workflows still name them by tag, which can be moved.

The end-to-end walkthroughs of Section 9.6, on integration and system testing, are not a gate. They run on
the maintainer's machine before a change is handed over.

### 10.2.2 Security in the pipeline

CodeQL has scanned the C# and TypeScript code and the workflows since 21 December 2026, on each
change to the two working branches and once a week. OpenSSF Scorecard, added the same day, rates the
repository's own practices. The NuGet and npm audits check the libraries against published
advisories, and Dependabot raises update requests for the libraries, the workflow actions and the
base images.

Three things are not scanned: the mobile client, because CodeQL does not support Dart; the container
image; and the running system. For those, the security work of Chapter 8 rests on review and tests,
a weaker guarantee. Section 13.4.2, on technical debt, lists the remedy.

## 10.3 Database Provisioning, Configuration and Secrets

When the container starts, the application applies any migration that has not yet run. A deploy
therefore cannot forget a migration, but a bad one stops the application from starting. The recovery
runbook has a scenario for that case.

Configuration comes from environment variables on the host, and the pipeline's values are held as
repository secrets, so no connection string or key is committed. Settings an administrator may
change, such as labels and fees, are kept in the database and need no deploy. The keys that protect
cookies and tokens are also stored there, because the container's disk is wiped at each deploy.

## 10.4 Observability

The application exposes two health addresses. One says only that the process is alive, and the host
probes it. The other checks the database, the file store, email and SMS and reports each separately.
Logs go to the container's output and are read in the host's log view. Every email the system tries
to send is recorded in a table, which is how a missing one-time code is traced. Governance actions
go to the audit log of Section 8.10, on governance integrity.

There is no alerting and no error-reporting service, so nobody is told when the system fails.
Section 12.10, on the limitations of the artefact, lists this gap.

## 10.5 Backup, Recovery, Release and Rollback

A script takes a dump of the database, records the row count of every table and keeps the newest 30 dumps.
The same script restores a dump into a scratch database and compares the counts. The restore drill of
NFR-R2 was run on 31 December 2026 against the local database: 95 tables and 7,811 rows came back
complete in 1.9 seconds. No daily backup is scheduled yet, so the daily part of NFR-R2 is not met. It has
to be scheduled before members use the system. Without it, a lost database would return with its schema, constitution
text and default settings, because code creates them, but member records, payments and votes would depend
on the database host's own copy.
Uploaded files are in the S3 bucket and survive a redeploy.

After each release the operator follows a short smoke test: the health address, a sign-in, a member
list with photographs and, if an election is open, its monitor page. The runbook covers three
failures: a migration that fails at start, loss of data and loss of uploaded files.

## 10.6 Operating Cost, Maintenance and Handover

RQ2 asks for an architecture the Association can afford. The single container, the hosted database
and the file bucket were chosen partly to keep the bill small; Section 6.2, on the alternatives considered,
gives the comparison. The feasibility study of Section 3.8 puts the cost at tens of dollars a year. That is
an estimate. No itemised bill has been kept, so the cost half of RQ2 has an estimate behind it and
not a measurement. The maintainer pays it personally until the Association has an account to pay from.

Maintenance has two parts. Dependency updates arrive as pull requests and need someone to read and
merge them. New features, fixes and the yearly election need someone who knows the code, and today
that is one person. The repository holds the handover material: a deployment checklist, the recovery
runbook, a guide to the host set-up and seven architecture decision records. These would help a
competent developer take over. They do not replace one.

## 10.7 Summary

The platform runs as one container with a hosted database and a file bucket, and every change
reaches it through the same tested pipeline. Migrations run at start, secrets stay outside the
repository, and a health address shows which service is failing. Alerting, a scheduled database
backup, and a scan of the container image and the running system are missing.
