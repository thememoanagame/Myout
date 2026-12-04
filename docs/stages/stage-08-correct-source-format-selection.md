# Stage 08 — Correct source selection: worst video, best audio

## Goal

Correct the Stage 07 format-selection regression. Myout must select the **worst available video stream** together with the **best available audio stream**, then extract and deliver the audio as MP3. The previous `worstaudio` selector incorrectly sacrificed audio quality.

## Mandatory context

- Read `AGENTS.md`, `docs/README.md`, `docs/architecture.md`, Stage 02, Stage 07 and this stage before changing code.
- Inspect the current yt-dlp adapter and confirm the installed yt-dlp version's format-selector semantics from its own help/documentation.
- Preserve the existing Blazor UI, URL validation, artifact lifecycle, retention, Docker deployment and systemd/homelab setup.
- Do not add automated test projects or suites.
- Validate by building and executing the application in Linux Docker; do not rely only on a Windows build or cross-publish.
- This stage corrects source selection only, plus directly related documentation.

## Required format selection

- Replace `--format worstaudio` with the explicit yt-dlp selector `worstvideo+bestaudio`.
- The selector must request the lowest-quality available video stream and the highest-quality available audio-only stream. yt-dlp/FFmpeg may merge the selected streams as an intermediate step; the final user-facing artifact remains audio-only MP3.
- Do not use `worstaudio`, `worst`, `best`, or a selector that chooses the lowest-quality audio.
- Do not silently fall back to a combined format or a lower-quality audio stream if either requested stream is unavailable. Let the extraction fail through the existing safe failure path.
- Keep argument-safe invocation through `ProcessStartInfo.ArgumentList`; do not introduce shell command strings.
- Preserve `--extract-audio`, `--audio-format mp3`, the current MP3 encoding-quality setting, output template, FFmpeg location, Deno configuration, timeout, cancellation, bounded process output, private temporary directories and cleanup.
- The application must not retain or expose the downloaded video/merged intermediate. Only the resulting MP3 may be handed to the existing artifact workflow.

## Scope

1. Update the yt-dlp format argument to `worstvideo+bestaudio`.
2. Verify the selector's actual behavior with a representative YouTube video that offers multiple video and audio formats. Capture yt-dlp's selected format IDs and confirm:
   - selected video format is the lowest-quality available video stream;
   - selected audio format is the highest-quality available audio stream;
   - the audio stream is not downgraded to `worstaudio`;
   - the final MP3 contains no video stream.
3. Confirm the video/merged intermediate is removed after extraction, including on failure, timeout and cancellation paths where practical.
4. Update architecture and media-engine documentation to describe the corrected selection policy. Mark Stage 07 as superseded by this correction; retain its historical measurements only as historical evidence, not as the desired behavior.
5. Keep playlist/channel rejection and all existing artifact lifecycle behavior unchanged.

## Out of scope

- UI or configuration changes.
- MP3 bitrate/encoding-quality changes.
- Playlist, channel or batch support.
- Cookies, authentication, proxying, retries or YouTube access-control circumvention.
- New dependencies, automated tests, CI/CD, Docker/Compose changes, deployment scripts or infrastructure changes.
- General download optimization beyond the required split selection of worst video and best audio.

## Acceptance criteria

- The adapter passes exactly the intended format selector `worstvideo+bestaudio` to yt-dlp.
- Runtime evidence from yt-dlp confirms that the selected video is the worst available video stream and the selected audio is the best available audio stream for the validation video. Do not infer source selection from the final MP3.
- The resulting downloadable artifact is a valid MP3 with the expected duration and no video stream.
- Downloaded video/merged intermediates are not retained in artifact storage or leaked from temporary work directories after a successful job.
- A supported single-video URL still completes through the existing UI and artifact workflow.
- Invalid and playlist/channel URLs continue to be rejected before yt-dlp starts.
- Existing timeout, cancellation, process cleanup, temporary-file cleanup, artifact retention and browser download behavior remain unchanged.
- `dotnet build Myout.slnx` succeeds and Linux Docker functional validation succeeds.
- Documentation consistently states worst video + best audio. Stage 07 is explicitly marked superseded/corrected and must not remain the active source-selection requirement.

## Completion report

Report:
- Changed files and exact yt-dlp selector/arguments.
- yt-dlp version and selected video/audio format IDs, resolutions, codecs, bitrates and source sizes observed during Linux validation.
- Evidence that the selected audio is the best available audio format and the video is the worst available video format for the validation item.
- Exact build and Docker commands, MP3 validity/duration, absence of video streams, and browser download result.
- Confirmation that temporary video/merged files are cleaned and Stage 03 artifact lifecycle behavior remains intact.
- Any limitation or deferred work.

Do not mark this stage complete without observed Linux Docker validation evidence.
