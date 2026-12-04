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

## Stage 08 implementation and validation

- **Status:** Complete (validated on 2026-12-03 in Linux Docker, `linux/amd64`, Engine `29.10.1`).
- **Implementation:** Updated `src/Myout/Infrastructure/Media/YtDlpProcessAdapter.cs` to pass `--format worstvideo+bestaudio` instead of `--format worstaudio` via `ProcessStartInfo.ArgumentList`, preserving `--ignore-config`, `--no-playlist`, `--extract-audio`, `--audio-format mp3`, `--audio-quality 0`, `--ffmpeg-location`, `--output`, `--no-progress`, optional `--js-runtimes deno:...`, timeout, cancellation, bounded diagnostics, private temporary storage, URL/playlist/channel validation, and Stage 03 artifact lifecycle behavior.
- **No-fallback check:** Verified that when either requested stream is unavailable (tested with `--format worstvideo[ext=nonexistent]+bestaudio --simulate`), `yt-dlp 2026.11.23` exits with code `1` (`ERROR: ... Requested format is not available`) without falling back to a combined format or downgraded audio stream.

### Linux Docker validation summary

Representative multi-format single-video URL: `https://www.youtube.com/watch?v=eRsGyueVLvQ` (*Sintel*, 14m48s / 888s), validated inside `myout:stage08` (`uid=10001(myout)`, `yt-dlp 2026.11.23`, `deno 2.9.8`, `FFmpeg/FFprobe 9.0.2`).

From `yt-dlp --list-formats` (sorted worst to best) and live extraction stdout (`[info] eRsGyueVLvQ: Downloading 1 format(s): 269+251`):

| Stream role | Format ID | Position in `--list-formats` | Resolution / Container / Protocol | Codec & bitrate (`ffprobe`) | Downloaded source size |
|---|---|---|---|---|---|
| Video (`worstvideo`) | `269` | First (lowest) video-only format (`144p`–`1080p` available) | `256x128` (24 fps) / `mp4` / `m3u8_native` (171 fragments) | `h264` (`avc1.4D400C`), `44,494` bps (stream `42,561` bps) | `4,939,132` bytes (`4.71 MiB`) |
| Audio (`bestaudio`) | `251` | Last (highest) audio-only format (`233`–`251` available) | `audio only` / `webm` (`matroska,webm`) / `https` | `opus`, `48000 Hz`, 2 ch, `129,725` bps | `14,400,537` bytes (`13.73 MiB`) |

Additional verification evidence:
- **Builds:** `dotnet build Myout.slnx` succeeded (`0` warnings, `0` errors); `docker build -t myout:stage08 .` succeeded (`linux/amd64`).
- **Stream merge and intermediate cleanup:** yt-dlp merged `audio.f269.mp4` + `audio.f251.webm` into `audio.mkv`, extracted `audio.mp3`, and removed `audio.f269.mp4`, `audio.f251.webm`, and `audio.mkv`, leaving only `audio.mp3`.
- **Live container argv & UI validation:**
  - Playlist (`https://www.youtube.com/watch?v=eRsGyueVLvQ&list=PL1234567890`) and channel (`https://www.youtube.com/@BlenderFoundation`) URLs were rejected in the live UI with `Enter a valid HTTPS link to one YouTube video. Playlists and channel links aren’t supported.` before starting yt-dlp.
  - Inspecting `/proc/<pid>/cmdline` inside `myout-stage08-test` during extraction confirmed direct `ArgumentList` execution of `/usr/local/bin/yt-dlp` with `--format worstvideo+bestaudio` and `--no-playlist`.
  - Extraction completed in `32.08s`, rendered `Your MP3 is ready.`, and served `/download/0LfmJIMA9ArbWMRNdk3CfIKCs3LUptB-6lfqksNfiBk` with `HTTP 200`, `Content-Type: audio/mpeg`, `Content-Disposition: attachment; filename=myout-0LfmJIMA9ArbWMRNdk3CfIKCs3LUptB-6lfqksNfiBk.mp3`, `25,849,964` bytes (SHA-256 `270680d7bb890e59e7b1ff5c2854e0f75882d5793cae6fbfbf03d84c6c8edf23` matched the container artifact).
- **Final MP3 validation (`/app/ffprobe`):** `format_name=mp3`, single stream `index=0` (`codec_type=audio`, `codec_name=mp3`, `sample_rate=48000`, `channels=2`, `bit_rate=232863` bps), `duration=888.047167s`, `size=25849964`, and `0` video streams (`-select_streams v` returned 0 lines).
- **Artifact lifecycle & cleanup:**
  - Temporary working directory (`ca72b6471fc84a05bc8fb700a5fd6ae9`) and all video/merged intermediates were removed after success; storage retained only the `0700` artifact directory and `0600` MP3/JSON owned by `myout:myout`.
  - Timeout drill (`MediaEngine__ProcessTimeoutSeconds=10`) returned the safe UI message (`Audio processing took too long. Please try again later.`) after `11.51s`, reaped all child processes (`yt-dlp`/`deno`), and removed the temporary working directory with zero leaked video/intermediate files.
  - Restart reconciliation removed planted stray files (`orphan-video/audio.mkv`, `stray.tmp`) while keeping the valid artifact downloadable (`HTTP 200`, `25,849,964` bytes).
  - Expiry cleanup deleted the expired artifact and metadata JSON after the 3-minute test retention elapsed, returning `HTTP 404` on `/download/{id}`.

### Limitations and deferred work

- Downloading `worstvideo+bestaudio` retrieves an extra lowest-quality video stream (`4.71 MiB` for `269` on *Sintel*, delivered via 171 HLS fragments) and performs an intermediate FFmpeg merge before MP3 extraction, which uses more bandwidth and temporary disk space than an audio-only `bestaudio` download; this matches the explicit Stage 08 policy.
- On videos where YouTube serves the lowest-ranked video stream via HLS (`m3u8_native`, e.g., `269`), yt-dlp may fetch many small fragments even when a smaller single-file HTTPS DASH 144p stream (`160`, `4.64 MiB`) exists; protocol/container sort tuning is out of scope for Stage 08.
- If a video has no separate video-only and audio-only streams (for example, only a muxed combined format), `worstvideo+bestaudio` intentionally fails through the safe error path rather than silently falling back.
