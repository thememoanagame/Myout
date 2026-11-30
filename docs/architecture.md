# Product and architecture

## Product flow
1. A visitor opens the Blazor Server UI and pastes one YouTube video URL.
2. The application validates the URL and presents clear progress/error states.
3. A server-side job invokes yt-dlp to retrieve the source and extract audio; FFmpeg may be used by yt-dlp for extraction/transcoding.
4. The resulting audio is written to a private temporary directory on a mounted disk volume.
5. The application returns the file as a browser download.
6. A background cleanup mechanism removes artifacts no later than 12 hours after creation, including artifacts left by an application restart.

## Initial deployment assumptions
- Linux Docker container; Linux x64 is the first target unless verified otherwise.
- Home server storage is a mounted persistent directory used only for temporary output.
- Internet ingress is provided by Cloudflare Tunnel; the application itself must not assume it is directly internet-facing.
- HTTPS is terminated by the tunnel/proxy. Configure forwarded headers and trusted proxy behavior explicitly in the deployment stage; never trust arbitrary forwarded headers.
- No database or external queue is required for the initial single-instance deployment.

## Architecture boundaries
- **Presentation:** Blazor Server components, forms, validation, progress and download UX.
- **Application:** request validation, job orchestration, status/result contracts and cancellation.
- **Infrastructure:** yt-dlp/FFmpeg process adapter, temporary artifact storage, retention cleanup.
- **Hosting:** dependency registration, configuration, health endpoints and container runtime.

Keep the current single-project template until complexity justifies a project split. Boundaries may be expressed with interfaces and folders first; avoid speculative Clean Architecture scaffolding.

## Media execution decisions
- yt-dlp is the primary downloader and audio extractor. FFmpeg is a runtime dependency for formats/conversions that require it; prefer yt-dlp's supported audio extraction options.
- Verify NuGet package contents and Linux binary availability from package metadata/source before adopting a wrapper. A managed wrapper is not proof that native executables are bundled.
- Use fixed executable locations and argument lists. Do not invoke a shell. Capture bounded stdout/stderr for diagnostics, redact user data, enforce timeout and cancellation, and dispose child processes reliably.
- Do not download an unbounded complete video into a byte array. Use a bounded stream or a private temporary source file with disk quotas; extraction output is the retained artifact.
- Support one video per request. Reject playlists and non-YouTube hosts.
- Use an opaque identifier for each job and a generated safe filename. Never use a video title as a path.
- Keep temporary artifacts outside the web root and serve them through an authorized application endpoint.
- Default maximum retention: 12 hours. Cleanup interval and retention are configurable, but retention must never exceed 12 hours in production configuration.

Stage 03 implements this lifecycle in the existing single project. `IArtifactJobService` adapts the existing `IMediaExtractionService` into Pending, Processing, Completed, Failed and Expired job states. `ArtifactStore` keeps generated MP3s and atomic JSON metadata under the configured absolute storage directory; identifiers are cryptographically random, and paths and names are generated on the server. The directory and files receive owner-only Unix permissions. A hosted cleanup service reconciles completed metadata at startup, removes abandoned output, and periodically deletes expired artifacts. Download streams hold a lease so cleanup waits until active transfers close. Job state stays in process memory while metadata supports restart reconciliation; no database or external storage is used.

Stage 02 uses the official yt-dlp Linux executable and Deno at configured paths; their pinned versions and installation belong to deployment configuration. Linux x64 FFmpeg/FFprobe binaries are supplied by the conditional `DevEnvy.FFmpeg.Binaries.LGPLv2.Runtime.linux-x64` package. The application invokes yt-dlp directly; yt-dlp invokes FFmpeg for MP3 extraction.

## Operational safeguards
Before public exposure, configure and enforce maximum duration, output size, concurrent jobs, process timeout, per-client rate limiting, storage quota and cleanup. Avoid leaking process output or server paths to the browser. The app must run as a non-root user in Docker.

## Legal and acceptable use
The UI must state that the user is responsible for having the necessary rights or permission and complying with applicable law and YouTube terms. Do not implement circumvention of DRM, access controls, or restrictions.
