# Report what the Tas Systems export leaves out (Q4) - SAM_Tas

Branch `fix/mollier-tas-export-q4` -> base `sow/2026-Q4` (base `922044fa`). Record date: 2026-12-25.
Companion: SAM_Systems, same branch name (a plant that Tas can simulate). Each works without the other.

## Status

PR open, **not merged**; merging needs owner approval.

## Why

`Convert.ToTPD` dropped components and connections without a word, discarded the text `TPDDoc.Simulate` returned, and answered
`true` for a simulation that had failed.

## Work done

- New public overload `ToTPD(..., SystemVentilationConversionContext, Core.Diagnostics)`. Existing overloads are kept.
- New codes:

| Code | Severity | Meaning |
|---|---|---|
| `TAS-TPD-001` | Warning | component not exported |
| `TAS-TPD-002` | Warning | air or liquid connection not exported |
| `TAS-TPD-003` | Warning | coil or fan with no energy group; its energy is not reported |
| `TAS-TPD-004` | Warning | room with no zone load from the building simulation |
| `TAS-TPD-005` | Error | Tas answered that the simulation failed (its text is quoted) |

- An unknown or empty Tas answer is a warning (`TAS-SIM-003`, `TAS-SIM-004`, existing codes).
- A group that is not drawable is reported and skipped; before, it stopped the export with a binder exception.

## Decisions and assumptions

- **Behaviour change, every overload:** `ToTPD` returns `false` when a requested simulation gets a known failure answer, and
  component results are then not copied. The document is still saved. Three SAM_Tas_Grasshopper components output this value.
- The Part O route sets `Simulate = false` and is not affected.
- Members of a replicated room group are copied by Tas from the first one and are not reported as lost.
- No Grasshopper wiring of the new report: that is an open owner decision.

## Files changed

`SAM.Analytical.Tas.TPD/Convert/ToTPD/TPD.cs`, new `Modify/AddConversionDiagnostics.cs`, `SAM.Core.Tas/Classes/TasDiagnosticCodes.cs`,
new `SAM.Analytical.Tas.TM59.Tests/TPDConversionDiagnosticsTests.cs`, this record.

## Tests and results (local; code head `a541beb812bcfde002b95e227f5682e1412c5678`, tested as the same files just before that commit)

- `msbuild SAM_Tas.sln -p:Configuration=Release`: 0 errors.
- `dotnet test SAM.Analytical.Tas.TM59.Tests -c Release`: 1262 passed, 0 failed.

Licensed Tas runs (local, not repeatable in CI):

- Old and new exporter, same input, native document read back with identifiers removed: identical for the Mollier system, `MVRE.json`
  and `VAV.json`. The other shipped templates were not compared.
- Fixed Mollier system: no report, full year simulated, `true`.
- Mollier system as converted before the companion fix: missing groups, unmatched room and "Sizing Flow Failed" reported, `false`.
- Minimal coil and boiler: boiler and both connections reported, "Plant room has no components" quoted, `false`.
- `MVRE`, `MV`, `CAV` against an unrelated building: unmatched room and Tas failure reported, no false loss of components.

Evidence is machine-local (`_p122_fix/results`, `_p122_fix/logs`), not in the repository.

## Unresolved, risks

- Dropped controllers are not reported.
- `Convert/ToSAM/SystemEnergyCentre.cs` also discards the answer of a simulation. Outside this change.

## Next step

Owner review; merge after the SAM_Systems companion.
