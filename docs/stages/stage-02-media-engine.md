# Stage 02 — yt-dlp and FFmpeg media engine

## Goal
Implement a server-side application service that processes one validated YouTube video URL and produces an audio artifact using Linux-compatible yt-dlp and FFmpeg executables.

## Scope
- Read all project rules and architecture docs first.
- Introduce an application-facing abstraction for starting an audio extraction job and a separate infrastructure adapter for process execution.
- Research candidate NuGet packages/wrappers and verify source, license, maintenance, target frameworks, native assets and Linux x64 behavior. Prefer a maintained package only when its binary/runtime behavior is proven. Otherwise use a small, explicit process adapter and install pinned official yt-dlp/FFmpeg binaries in the later Docker stage.
- Do not assume the NuGet package includes Linux binaries. Document exact binary provenance and version strategy.
- Invoke yt-dlp with argument-safe APIs; configure audio extraction and output format explicitly. Use FFmpeg when required.
- Use bounded temporary source/output files or streaming with hard limits; never load an unbounded video into memory.
- Add cancellation, timeout, bounded process output, exit-code handling, structured redacted logs and typed failure results.
- Restrict URL validation to the supported single-video YouTube hosts/routes from Stage 01.

## Out of scope
Public download endpoint and retention cleanup (Stage 03), Docker image (Stage 05), broad operational controls (Stage 04).

## Acceptance criteria
- A valid URL can be processed by the media engine in a controlled integration test/environment with Linux binaries.
- Invalid URLs never start a process.
- Process arguments cannot be altered through shell injection; no shell is used.
- Cancellation/timeout terminates and reaps the child process.
- Failures return safe user-facing categories while detailed diagnostics remain server-side and redacted.
- Temporary working files are private and cleaned after success/failure.
- Tests cover success, non-zero exit, missing executable, cancellation, timeout, and malformed input; build and tests pass.
- Package/binary decision, versions, licenses and Linux compatibility evidence are documented.
