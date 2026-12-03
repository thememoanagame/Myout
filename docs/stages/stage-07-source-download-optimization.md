# Stage 07 — Minimize source media download size

## Goal

Reduce the time and bandwidth required to retrieve a YouTube source before MP3 extraction by selecting the smallest available audio-only source format instead of the highest-quality audio stream.

The application produces MP3 audio, so downloading video streams is unnecessary. The current Stage 02 implementation selects `bestaudio`, which is audio-only but prioritizes the best available audio quality and can therefore download a larger source than this personal-use workflow needs.

## Mandatory context

- Read `AGENTS.md`, `docs/README.md`, `docs/architecture.md`, this stage, and inspect the current media extraction implementation before changing code.
- Preserve the existing Blazor UI, artifact lifecycle, retention behavior, Docker deployment and systemd/homelab setup.
- Do not add automated test projects or suites.
- Validate with a Linux Docker execution, not only a Windows build or cross-publish.
- This stage changes only source-format selection and directly related media-engine documentation.

## Scope

- Change yt-dlp source format selection from the current best-audio choice to the lowest-quality available audio-only format using yt-dlp's audio-only format selector (for example, `worstaudio`).
- Ensure the selected format contains audio and does not select or download a video stream. Do not use a generic `worst` selector, which may select a combined audio/video format.
- Do not silently fall back to a video-containing format if an audio-only format is unavailable. Return the existing safe media-extraction failure category and keep detailed diagnostics server-side and redacted.
- Keep the existing MP3 extraction flow, generated output naming, private temporary directory, timeout, cancellation, process-output bounds, cleanup and artifact handoff.
- Keep the current MP3 output format. Do not introduce unrelated UI, configuration, storage, concurrency or deployment changes.
- Keep argument-safe process invocation through `ProcessStartInfo.ArgumentList`; do not introduce shell commands.
- Document the trade-off: choosing the lowest-quality audio-only source can reduce transfer size and startup/download time, but it also reduces source fidelity. MP3 transcoding cannot restore quality that was absent in the downloaded source.
- Inspect actual yt-dlp format-selection behavior and current adapter arguments before implementation. Do not assume the selector is working solely because the process exits successfully.

## Playlist behavior

The existing product contract accepts one YouTube video per request and rejects playlist/channel URLs. Preserve that behavior. Playlist downloading or batch processing is explicitly out of scope; references to playlists in performance reports must not be interpreted as authorization to add playlist support.

## Out of scope

- Downloading playlists, channels, or multiple videos.
- Downloading video streams at a lower resolution; Myout extracts audio and should not download video at all.
- Changing MP3 bitrate/encoding quality, unless the implementation demonstrates that a narrowly scoped adjustment is required to meet the source-download goal and the trade-off is explicitly documented.
- Concurrent downloads, queueing, retries, cookies, authentication, proxying, rate-limit circumvention or other YouTube access workarounds.
- UI redesign, new settings, new NuGet dependencies, Docker/Compose changes, CI/CD or automated tests.

## Acceptance criteria

- The yt-dlp invocation explicitly selects the lowest available audio-only source format and never intentionally selects a video-containing format.
- There is no fallback that can download a video stream when an audio-only format is unavailable.
- A supported single-video URL still produces a valid downloadable MP3 through the existing artifact workflow.
- The selected source format is confirmed from yt-dlp's actual format selection/output or equivalent reliable diagnostic evidence; do not infer it from the MP3 output alone.
- A representative long video completes extraction in Linux Docker, and the selected source's downloaded byte size is recorded for comparison where practical.
- Invalid and playlist URLs continue to be rejected before starting yt-dlp.
- Cancellation, timeout, process cleanup, temporary-file cleanup, artifact retention and browser download behavior remain unchanged.
- `dotnet build Myout.slnx` succeeds, and the Linux Docker functional validation succeeds.
- Update the Stage 02 media-engine documentation and architecture documentation only where needed to record the new source-format decision and its trade-off. Mark this stage complete only after the acceptance criteria have evidence.

## Completion report

Report:
- Changed files and the exact yt-dlp format selector/arguments.
- The selected source format, container/codec and downloaded source size observed during Linux validation.
- Comparison with the previous `bestaudio` selection when a repeatable comparison is practical.
- Exact build and Docker commands, MP3 validity/duration and browser download result.
- Confirmation that playlist rejection and all Stage 03 artifact lifecycle behavior remain intact.
- Any limitation or deferred optimization.
