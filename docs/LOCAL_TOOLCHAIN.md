# Local toolchain

The checks need the same versions as `.github/workflows/ghcaa-ci-standard.yml`: .NET 11 and
Flutter 3.41.5. An older SDK on `PATH` fails the backend build with `NETSDK1045`.

To keep the machine's own SDKs, unpack copies elsewhere and point one shell at them.

## .NET

```bash
export DOTNET_ROOT='<sdk folder>'
export PATH="<sdk folder in /d/... form>:$PATH"
export DOTNET_MULTILEVEL_LOOKUP=0
python scripts/ci-local.py --only backend
```

If you also move `TEMP`, the `ci-local.py` logs move with it, to `<TEMP>/ghcaa-ci-local/`.

## Flutter

```bash
cd GHCAA.Mobile
PUB_CACHE='<cache folder>' <flutter folder>/bin/flutter analyze
PUB_CACHE='<cache folder>' <flutter folder>/bin/flutter test --exclude-tags golden
```

Running a second Flutter rewrites `flutter.sdk` in `android/local.properties`. Put your usual path
back afterwards, or the next Android build uses the copy.

## API snapshot

If `swagger-diff` fails after an intended API change, copy `swagger.generated.json` from the
`ci-local.py` log folder over `docs/api/swagger.json` and log the change in
`docs/API_CONTRACT_REGISTRY.md`.
