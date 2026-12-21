## Description
Please include a summary of the changes and the related issue. List any dependencies that are required for this change.

## Type of Change
- [ ] Bug fix (non-breaking change which fixes an issue)
- [ ] New feature (non-breaking change which adds functionality)
- [ ] Breaking change (fix or feature that would cause existing functionality to not work as expected)
- [ ] Quality/Refactoring (DRY, Performance, Tech Debt)
- [ ] Documentation update

## Verification Checklist
- [ ] **API Tests Passed**: `dotnet test GHCAA.Tests`
- [ ] **Web UI Tests Passed**: `npm run test:unit`
- [ ] **Mobile Tests Passed**: `flutter test`
- [ ] **Linting Passed**: `dotnet format`, `npm run type-check`, `flutter analyze`
- [ ] **Local CI passed**: `python scripts/ci-local.py` (runs every layer the way CI does)
- [ ] Visual regression checked on both Mobile and Web.
- [ ] Terminology matches core platform standards.

## Related Issues
Fixes # (issue)
