# Stage 03 — Temporary audio artifacts and browser download

## Goal
Expose the processed audio as a browser download and guarantee temporary storage cleanup within 12 hours.

## Scope
- Add opaque job/artifact identifiers and a server-side status/result contract.
- Save output outside web root in a configured private directory using generated filenames and restrictive permissions.
- Add a download endpoint/stream that never accepts a caller-supplied filesystem path.
- Ensure only completed, existing artifacts can be downloaded; prevent path traversal and cross-job identifier guessing with sufficiently random identifiers.
- Add a hosted cleanup service that removes expired artifacts, handles stale partial files, and performs startup reconciliation after restarts.
- Make retention configurable with a hard maximum of 12 hours; record creation/expiry metadata safely. Avoid requiring a database for a single-instance first release; use robust filesystem metadata/atomic writes where suitable.
- Ensure cleanup does not delete an artifact while it is being downloaded; handle concurrent downloads safely.
- Update UI to show real processing status and a download action only when the artifact is ready.

## Acceptance criteria
- End-to-end request produces a valid audio file and browser download.
- Artifact paths are generated internally and remain under the configured storage root.
- Files expire and are deleted no later than 12 hours after creation, including after restart.
- Partial/failed outputs are cleaned; active downloads are not corrupted by cleanup.
- No raw filesystem path or process details are exposed.
- Automated tests cover lifecycle, expiry, restart reconciliation, download headers, missing/expired ids and concurrent cleanup/download.
