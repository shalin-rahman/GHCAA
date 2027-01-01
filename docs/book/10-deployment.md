# Chapter 10 — Deployment and Operations

This chapter covers how the platform is released and run, and whether the Association could keep it running after the project ends. Section 10.6 carries the evidence for RQ2.

## 10.1 Deployment Architecture, Environments and Containers

The platform runs as one container on Render. The web client is built first and copied into the API's static folder, so one process serves both the pages and the data. The database is PostgreSQL hosted by Neon, and uploaded files go to an S3 bucket. The mobile client has its own workflow, which tests it and produces the Android package.

The system runs in three places. A developer machine uses a local PostgreSQL database. The shared environment, called preprod, uses the hosted services just named. Each pull request also gets its own branch of the Neon database, which expires after fourteen days.

The deployment is limited to one instance, because the output cache and two configuration caches live in the memory of that process and a second instance would serve stale answers.

## 10.2 Continuous Integration and Continuous Deployment

A change reaches preprod only through the pipeline, following the practice that every change takes the same tested path to release [49].

### 10.2.1 Pipeline stages and the quality gates actually enforced

A push to the preprod branch first runs three checks: backend formatting with the authorisation catalogue, the web client's types, and the mobile client's static analysis. The three test suites run next, and then the API and web client are built. Only when all of these pass does the deploy job confirm that the database can be reached and ask Render to start the new container.

Pull requests run the same jobs and are never deployed. The workflow for the main branches adds a dependency audit, coverage reports and the API contract check. The preprod workflow pins each third-party action to a commit; the others name them by tag, which can be moved. The end-to-end walkthroughs of Section 9.6 are not a gate.

### 10.2.2 Security in the pipeline

CodeQL and OpenSSF Scorecard were added on 21 December 2026. The NuGet and npm audits check the libraries against published advisories, and Dependabot raises update requests. The mobile client is not scanned, because CodeQL does not support Dart, and neither is the container image or the running system. For those, the security work of Chapter 8 rests on review and tests, a weaker guarantee.

## 10.3 Database Provisioning, Configuration and Secrets

When the container starts, the application applies any migration that has not yet run. A deploy cannot forget a migration, but a bad one stops the application from starting. Configuration comes from environment variables on the host, and no connection string or key is committed. Settings an administrator may change, such as labels and fees, are kept in the database and need no deploy.

## 10.4 Observability

The application exposes two health addresses. One says only that the process is alive. The other checks the database, the file store, email and SMS and reports each separately. Every email the system tries to send is recorded in a table, which is how a missing one-time code is traced. There is no alerting and no error-reporting service, so nobody is told when the system fails.

## 10.5 Backup, Recovery, Release and Rollback

A script takes a dump of the database, records the row count of every table and keeps the newest 30 dumps. The same script restores a dump into a scratch database and compares the counts. The restore drill of NFR-R2 was run on 31 December 2026 against the local database: 95 tables and 7,811 rows came back complete in 1.9 seconds.

No daily backup is scheduled yet, so the daily part of NFR-R2 is not met. It has to be scheduled before members use the system. Without it, a lost database would return with its schema, constitution text and default settings, but member records, payments and votes would depend on the database host's own copy.

After each release the operator follows a short smoke test. The runbook covers three failures: a migration that fails at start, loss of data and loss of uploaded files.

## 10.6 Operating Cost, Maintenance and Handover

RQ2 asks for an architecture the Association can afford. The feasibility study of Section 3.8 puts the cost at tens of dollars a year. No itemised bill has been kept, so the cost half of RQ2 has an estimate behind it and not a measurement. The maintainer pays it personally until the Association has an account to pay from.

Dependency updates arrive as pull requests and need someone to read and merge them. New features, fixes and the three-yearly election need someone who knows the code, and today that is one person. The repository holds the handover material: a deployment checklist, the recovery runbook, a guide to the host set-up and seven decision notes, kept apart from the decisions of Table 6.1. These would help a competent developer take over. They do not replace one.
