# Contributing to GHCAA

This file covers how changes get into the repository.

## Before you start

- You need the .NET 11 SDK and Node.js 22+. Flutter is needed only for the mobile app.
- Check [open issues](https://github.com/shalin-rahman/GHCAA/issues) so you do not repeat work.
- For anything larger than a small fix, open an issue first and describe the problem.
- Local setup is in the [README](README.md#getting-started).

## How changes are made

Open work follows [docs/MASTER_EXECUTION_PLAN.md](docs/MASTER_EXECUTION_PLAN.md). Each item is a session card with its steps and tests. Pick an item from [docs/TODO.md](docs/TODO.md) or open an issue.

API and business-rule changes touch the backend, the web app and the mobile app. Check all three clients and record route or DTO changes in [docs/API_CONTRACT_REGISTRY.md](docs/API_CONTRACT_REGISTRY.md).

When you change behavior:

1. Add or update focused tests.
2. Update the docs that describe the behavior.
3. Run `python scripts/ci-local.py` (`--quick` for a fast pass, `--only backend|web|mobile|contract` for one layer).

Repo rules that trip people up:

- Validation uses DataAnnotations. FluentValidation validators are not run.
- A migration needs its `.Designer.cs` file or it is skipped.
- `Seed/*.json` only seeds a new database.
- Dates show as `dd-MM-yyyy` on every client. Do not format them by hand.

## Pull requests

- Keep each PR to one concern and link the issue it addresses.
- Say what you tested and how.
- If an AI agent wrote part of the change, say so in the description.
- Never commit `.env` files, connection strings or diagnostic logs.

## Reporting security issues

Do not open a public issue. See [SECURITY.md](SECURITY.md).

## Code of conduct

Participation is covered by the [code of conduct](CODE_OF_CONDUCT.md).
