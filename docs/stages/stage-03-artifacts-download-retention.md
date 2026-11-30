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

## Verification performed

Automated tests are not required for this stage by the project decision. Verification was performed through a temporary Linux Docker runtime and code inspection; no automated test project or suite was added.

- `dotnet build Myout.slnx` — passed with 0 warnings and 0 errors.
- Published and started the app in a temporary `mcr.microsoft.com/dotnet/sdk:11.0` Linux container on `127.0.0.1:8080`, running the application as UID 10001. The temporary setup exported `DEBIAN_FRONTEND=noninteractive` before `apt-get`; the reported Dialog/Readline/Teletype debconf frontend warnings did not recur. This is validation setup only; no production Dockerfile or Compose file was added.
- Submitted `https://www.youtube.com/watch?v=jNQXAC9IVRw` through the Blazor UI. The UI showed processing and then a ready download action; container logs confirmed the app was listening and completed the extraction.
- Downloaded the MP3 from the UI endpoint. The response was `200`, `Content-Type: audio/mpeg`, and an attachment filename generated as `myout-{opaque-id}.mp3`. The saved 331,052-byte file was identified by FFprobe as MP3 with a 19.005542-second duration.
- A missing identifier and an identifier whose artifact had been cleaned up both returned `404`; neither returned a file. The endpoint code also maps a retained-but-expired record to `410`, though that intermediate response was not separately observed in this run.
- With one-minute retention and a five-second cleanup interval, the artifact and metadata were removed after expiry. A separate startup reconciliation run removed stale metadata, orphan output, and an incomplete artifact directory.
- For the active-download check, a disposable artifact was enlarged and downloaded through a throttled client. After the artifact TTL elapsed, the client process was still active and the artifact file remained present. After ending that client, cleanup removed the artifact and its route returned `404`.
- Storage inspection in the Linux container showed the artifact root and per-artifact directory at mode `700`, and metadata and MP3 files at mode `600`, owned by the non-root `myout` user.

The UI expiration indicator was also verified live: with one-minute retention, the page changed from a ready download action to “This download has expired.” after cleanup removed the artifact metadata.
