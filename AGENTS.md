# Myout — Agent Instructions

## Project purpose
Myout is a self-hosted Blazor Server application that accepts a user-provided YouTube URL, extracts audio with yt-dlp (and FFmpeg when required), stores the resulting audio temporarily on local disk, and serves it for download. Deployment target is a Linux Docker container on a home server, exposed through a Cloudflare Tunnel.

## Mandatory workflow
1. Read `docs/README.md`, `docs/architecture.md`, the target stage document, and this file before changing code.
2. Implement only the requested stage. Do not anticipate later stages or broaden scope.
3. Inspect the existing solution and preserve its working Blazor template unless a stage explicitly requires a change.
4. Use .NET 11 and the pinned SDK in `global.json`; preserve nullable reference types and implicit usings.
5. Prefer small, cohesive changes, async APIs, cancellation support, dependency injection, and testable boundaries.
6. Add or update automated tests for behavior introduced in the stage. Never claim tests passed unless actually executed.
7. Run the relevant tests and `dotnet build Myout.slnx`; report exact commands and outcomes.
8. Update stage status only when its acceptance criteria are demonstrably met. Do not mark future stages complete.

## Product and security constraints
- Accept only valid YouTube video URLs; do not accept arbitrary remote URLs or playlist/channel URLs unless a later stage explicitly changes this.
- Treat all submitted URLs and metadata as untrusted input.
- Never construct shell command strings from user input. Invoke processes with argument-safe APIs (e.g. ProcessStartInfo.ArgumentList), fixed executable paths, bounded execution time, and cancellation.
- Do not expose arbitrary filesystem paths, process output, stack traces, or internal server details to clients.
- Do not run yt-dlp or FFmpeg as root in the container.
- Apply resource limits: maximum media duration/size, concurrent jobs, process timeout, and storage quota must be configurable and enforced before production exposure.
- Downloaded files are temporary artifacts, not a permanent media library. Default retention is at most 12 hours; cleanup must be resilient to restarts.
- Prefer streaming/process piping and bounded temporary storage; never buffer an unbounded video in application memory. The product requirement describes an in-memory download, but agents must challenge unsafe/unbounded buffering and implement bounded streaming/spooling instead.
- Use generated opaque job/file identifiers; never use a remote title as a filesystem path.
- Prevent path traversal, symlink escapes, filename collisions, and unauthorized cross-job downloads.
- Do not add authentication, accounts, databases, queues, or external storage unless a stage explicitly requests them.
- Do not bypass YouTube access controls, DRM, paywalls, or download private/restricted content. Display a clear notice that users must have rights/permission to download content and comply with applicable law and platform terms.

## Architecture and code quality
- Keep UI, application orchestration, and infrastructure/process execution separated through explicit interfaces.
- Keep the Blazor UI thin; do not run long media processes on the circuit thread.
- Use strongly typed options with validation for operational settings.
- Use structured logging; redact query strings/tokens and avoid logging full user URLs.
- Do not add NuGet dependencies without explaining why and checking Linux compatibility, maintenance, license, and transitive dependencies.
- For yt-dlp/FFmpeg, verify the exact package's supported platforms, binary provenance, license, update mechanism, and executable resolution. Do not assume a package bundles Linux binaries merely from its name.
- Pin container base images and tool versions where practical; support Linux x64 initially unless a stage specifies additional architectures.
- Do not commit secrets, cookies, browser profiles, downloaded media, local configuration, or generated binaries.

## Stage discipline
The stage prompt is the scope contract. If a requirement is ambiguous or unsafe, document the concern and choose the smallest safe implementation; do not silently expand scope. At the end, provide changed files, design decisions, commands run, test/build results, known limitations, and any deferred work.
