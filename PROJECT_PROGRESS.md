# Project progress: SAM_Tas (2027-Q1)

Last updated: 2026-12-29. Active quarter: `sow/2027-Q1`. Frozen quarter: `sow/2026-Q4`.

This file starts the 2027-Q1 record. It does not repeat Q4 history: read the frozen Q4 record with `git show f9b3ba88040d35b20e3c13f7798a8d4997d4bb6d:PROJECT_PROGRESS.md`.

## Closeout: SAM_Tas#111 (2027-Q1 bootstrap) - 2026-12-29

- **PR/status:** [SAM_Tas#111](https://github.com/SAM-BIM/SAM_Tas/pull/111) merged into `sow/2027-Q1` at `f9d1f08cf247d65f32bee469ead45fb829e757a8` on 2026-12-29, on the owner's instruction.
- **Work:** agent files restored from Q4 with 2027-Q1 references (stale Q4 wording corrected before merge), progress record started, 39 deferred internal files removed (lists in the PR).
- **Validation:** PR checks passed; post-merge runs: [Build (Windows) success](https://github.com/SAM-BIM/SAM_Tas/actions/runs/52581883931).
- **Remaining gaps:** no review was posted. Removed files remain on `sow/2026-Q4`.
- **Follow-up:** keep `sow/2027-Q1` open until the end of March 2027, then release to `master` through `release/2027-Q1` without the internal agent files.

## Frozen Q4 reference

- Frozen branch: `sow/2026-Q4` at `f9b3ba88040d35b20e3c13f7798a8d4997d4bb6d`. Do not commit to it, except a post-merge docs-only closeout the owner has approved.
- Q4 release: `master` at `b003f8804dd3bbbf3fb0cc645fb663effa5e25fe` after [SAM-BIM/SAM_Tas#110](https://github.com/SAM-BIM/SAM_Tas/pull/110) (release PR, merged by the owner).

## Unfinished work carried into 2027-Q1

- A separate reviewed SAM PR records S10 in the roadmap as "accepted with one declared validation limitation", carrying the limitation (not started).
- S11 not started: owner start only.

## Log

- 2026-12-29: `sow/2027-Q1` created from `master`. `AGENTS.md` and `CLAUDE.md` restored from the frozen Q4 commit; quarter references updated. Deferred internal documents removed in the bootstrap PR (lists in its description).
