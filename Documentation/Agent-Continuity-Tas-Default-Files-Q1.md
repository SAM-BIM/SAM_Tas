# Default Tas files: fall back to the installed copy

Internal continuity record: do not promote to `master`.

PR base: `sow/2027-Q1`. Branch: `fix/tas-default-files-installed-q1`.
Validated content SHA: `9d7cbbc2c096d213b3dabc8b9c287ac18cfadc6d`.

## Status

Fix and tests complete. Owner approved merging once checks pass, for a new unpublished SAM_Deploy test installer (SAM_Deploy#72).

## Fault

`Query.DefaultPath` joined the file name to one folder, `Analytical\Tas` below the SAM Analytical resources folder.
When `Documents\SAM\resources\Analytical` held any file (on the owner's machine, two old GenOpt files), that folder was
chosen and the installed `Calendars.tcr` and Part L `.tic` were not found. This affected the defaults of
`TasCreateTBDByPartL` and `Create.TBD_ByPartL`. Older than SAM#252, which fixed the same fault for SAM's own files.

## Change

- `SAM_Tas/SAM.Analytical.Tas/Query/DefaultFilePath.cs`: uses `Core.Query.ResourcesPath` (SAM#252), which looks up each
  file separately. The user's own copy still wins. The method signature is unchanged.
- `SAM_Tas/SAM.Analytical.Tas.TM59.Tests/DefaultPathTests.cs`: two tests (fallback, and user copy wins).
- `Query.ResourcesDirectory()` is unchanged; nothing else in SAM_Tas uses it now.

Dependency: needs SAM at or after SAM#252.

## Validation (local, 2026-12-30)

- `SAM_Tas.sln` Release build: 0 errors.
- `dotnet test SAM_Tas\SAM.Analytical.Tas.TM59.Tests\SAM.Analytical.Tas.TM59.Tests.csproj -c Release`: 1264 of 1264 passed.
- The two new tests fail with the old code and pass with the fix.
- With the owner's real folders (only the two GenOpt files in Documents), both defaults resolve to existing files in
  `%APPDATA%\SAM`.
- Not verified: the Grasshopper component in Rhino, or a real Tas run.

## Trap

Building `SAM.Core.Tas` copies the Tas resources to `Documents\SAM` as well as `%APPDATA%\SAM`. On a machine that has
built SAM_Tas this hides the fault, so retest with those files absent from Documents.

## Next step

Merge after checks pass, add the closeout, move the SAM_Tas pin in SAM_Deploy#72 and build an unpublished installer.
