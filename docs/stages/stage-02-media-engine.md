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

## Package and binary research

Research was verified on 2026-11-30 against NuGet package archives and upstream release documentation.

| Candidate | Verified contents and license | Decision |
|---|---|---|
| `YoutubeDLSharp` 1.2.0 | BSD-3-Clause .NET wrapper; its README requires separately available yt-dlp, FFmpeg and optionally Deno. The nupkg contains no platform executables. | Not added; direct process execution gives the required argument, timeout and diagnostic controls without a wrapper dependency. |
| `ytdlp-executable` 2026.8.19 / `ManuHub.Ytdlp` 6.11.23 | The former is marked legacy and depends on the latter. The latter documents only `Tools/yt-dlp.exe`, so neither provides Linux x64 yt-dlp. | Not added. |
| `DevEnvy.FFmpeg.Binaries.LGPLv2.Runtime.linux-x64` 9.0.2.1800 | The 33.5 MB nupkg contains `runtimes/linux-x64/native/ffmpeg`, `ffprobe`, and required shared libraries. Its notice identifies FFmpeg 9.0.2 and LGPL-2.1-or-later; the package provides corresponding source and build provenance. | Selected only when `RuntimeIdentifier` is `linux-x64`. The package target runs `chmod +x` after build/publish on Unix. A Linux publish places the tools with the application; a non-RID build stores them below `runtimes/linux-x64/native`. |
| `DenoHost.Runtime.linux-x64` 2.9.8 | MIT NuGet package containing a 96 MB Linux x64 Deno executable. The archive had no executable mode and no verified extraction/chmod target. | Not added; use the official Deno binary at a configured path instead of relying on unverified package runtime behavior. |

The official yt-dlp stable release at research time was `2026.11.23`. Its official `yt-dlp_linux` asset is a standalone Linux x86_64 executable for glibc 2.17+, distributed under GPL-3.0-or-later (PyInstaller build); verify the release SHA-256 when installing it. The official Deno release at research time was `v2.9.8` (MIT). Current yt-dlp documentation says `yt-dlp-ejs` and a supported JavaScript runtime are needed for full YouTube support, and recommends Deno. `MediaEngine:YtDlpPath` and `MediaEngine:DenoPath` point to these externally installed binaries. They must be pinned in the later deployment stage; this application does not download or update executables at runtime.

`ffprobe` is shipped with the selected FFmpeg runtime package and can be found beside `ffmpeg`. yt-dlp uses it as needed; the application does not invoke it independently. The package is conditional so the ordinary solution build does not download Linux binaries. Linux deployment must publish with `-r linux-x64` (or configure an externally installed FFmpeg executable via `MediaEngine:FFmpegPath`).

## Stage 02 implementation

- `IMediaExtractionService` returns a generated private MP3 path or a safe failure category; no UI or download endpoint consumes it yet.
- The service reuses `YouTubeVideoUrlValidator` before creating storage or starting a process.
- yt-dlp runs directly with `ProcessStartInfo.ArgumentList`, `--format worstaudio` (originally `--format bestaudio` in Stage 02; updated in Stage 07 to minimize source download size by selecting the lowest available audio-only format without falling back to video-containing streams, trading source fidelity that MP3 transcoding cannot restore), `--extract-audio`, MP3 quality 0, `--no-playlist`, and a generated output template. It does not use a shell or the remote title for filenames.
- The process runner captures up to 8,192 characters from each output stream, enforces a configurable timeout, kills the child process tree on cancellation/timeout, and waits for process exit. Diagnostics are redacted before server logging and are not returned in results.
- Temporary work directories use random names, are created outside `wwwroot`, and are restricted to the current user on Unix. Source/intermediate files are removed after success; the returned MP3 remains in its private directory for the caller. Failed jobs remove the whole work directory.
- A functional Linux Docker validation completed on 2026-11-30.

## Code review and validation

The implementation was reviewed and corrected as follows:

- yt-dlp, FFmpeg and Deno are resolved through explicit absolute or application-relative executable paths. User URLs are passed only as individual `ArgumentList` entries. No shell or `/bin/sh` is used.
- stdout and stderr are read concurrently and independently capped at 8,192 characters. Additional output is discarded and marked as truncated only in the internal process result.
- the timeout and cancellation token are linked. On cancellation or timeout, the child process tree is killed and the runner waits for reaping before propagating `TimedOut` or `Cancelled`.
- success retains only `audio.mp3` inside a random opaque work directory and removes intermediate source files. Failure and missing-output paths delete the entire work directory in the `finally` block.
- the configured temporary root and each work directory are outside `wwwroot`, the temporary root/work directory modes are restricted to `0700`, and the MP3 mode is restricted to `0600` on Unix.
- URL diagnostics and query values are redacted before server logging. User-facing results expose only typed failure categories.
- a configured FFmpeg path can be used directly. Without it, the adapter checks the application output, the Linux RID-native package location, and `/usr/bin/ffmpeg`.
- the optional configured Deno path is passed to yt-dlp only when the file exists.

## Linux Docker evidence

Validation image: `mcr.microsoft.com/dotnet/sdk:11.0`, Docker server Linux/amd64.

Effective executable versions and paths:

- yt-dlp `2026.11.23` at `/usr/local/bin/yt-dlp`
- Deno `2.9.8` at `/usr/local/bin/deno`
- FFmpeg `9.0.2.1800` package build at `/app/publish/ffmpeg`
- FFprobe `9.0.2.1800` package build at `/app/publish/ffprobe`

Both FFmpeg tools were restored with mode `0755` and are x86_64 Linux executables.

Key commands executed:

```text
docker run --rm \
  -v D:\src\Myout:/src \
  -v C:\Users\wesll\.copilot\session-state\03dafc58-6065-4fcf-8582-6d164c703db5\files:/runner \
  mcr.microsoft.com/dotnet/sdk:11.0 bash -lc '...'

dotnet publish /src/src/Myout/Myout.csproj \
  -c Release -r linux-x64 --self-contained false -o /app/publish

/usr/local/bin/yt-dlp --version
/usr/local/bin/deno --version
ls -l /app/publish/ffmpeg /app/publish/ffprobe
```

The temporary validation runner invoked `MediaExtractionService` directly with:

```text
https://www.youtube.com/watch?v=jNQXAC9IVRw
```

Observed result:

- process exit category: success
- `MP3_EXISTS=True`
- MP3 length: `331052` bytes
- FFprobe exit code: `0`
- FFprobe format: `mp3`
- FFprobe duration: `19.005542` seconds
- work directory: `/var/tmp/myout-media/f28c26cccee3448e8b3e9c15da454006`
- work directory mode: `0700`
- outside `wwwroot`: `True`
- validation cleanup: work directory removed

## Remaining limitations

- no automated test project was added, per this validation request
- cancellation and timeout should receive dedicated future automated or container process drills, but the runner implementation and real Linux extraction were inspected and exercised
- public YouTube availability can change; the recorded run used a public video and passed FFprobe validation
- maximum duration, output size and storage quota remain Stage 04 work
- artifact retention/cleanup remains Stage 03 work
- Dockerfile and production container setup remain Stage 05 work
