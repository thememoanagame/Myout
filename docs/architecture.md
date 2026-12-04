# Product and architecture

## Product flow
1. The user opens the Blazor Server UI and pastes one YouTube video URL.
2. The application validates the URL and presents progress/error states.
3. A server-side job invokes yt-dlp to retrieve the selected source streams and extract audio; FFmpeg may be used to merge streams and perform extraction/transcoding.
4. The resulting MP3 is written to a private temporary directory on a mounted disk volume.
5. The application returns the file as a browser download.
6. A background cleanup mechanism removes artifacts no later than 12 hours after creation, including artifacts left by an application restart.

## Product constraints
- Personal-use homelab application, single instance and Linux x64 target initially.
- Optimize for a straightforward, maintainable deployment rather than production SaaS requirements.
- No database, external queue, authentication system, multi-instance support, or external storage.
- No automated test project or suite is required. Validate through code inspection, build, and functional Linux Docker execution.
- No CI/CD or automatic deployment. The operator manually runs Docker Compose commands.

## Runtime topology
- Myout runs in its own non-root container and listens on internal HTTP port 4200.
- Cloudflared runs as a separate container with `user: root`, per the operator's explicit homelab requirement.
- Myout and Cloudflared share a private Docker network; Cloudflared forwards the named tunnel ingress to `http://myout:4200`.
- Myout's port is not published to the host. The tunnel is the only intended ingress path.
- Cloudflare Tunnel Compose configuration is separate from the Myout application configuration.
- Cloudflared receives `TUNNEL_TOKEN` from a dedicated env file using the Docker Compose `KEY=VALUE` format. The file is excluded from Git and restricted on the host with mode `0600`.
- Myout may have its own optional `.env` file for non-secret application configuration. It must never contain or source the Cloudflare token file.
- Artifact storage is a persistent host directory mounted at `/var/lib/myout/artifacts` and writable by the container's non-root application user.

## Architecture boundaries
- **Presentation:** Blazor Server components, forms, validation, progress and download UX.
- **Application:** request validation, job orchestration, status/result contracts and cancellation.
- **Infrastructure:** yt-dlp/FFmpeg process adapter, temporary artifact storage, retention cleanup.
- **Hosting:** dependency registration, configuration and container runtime.

Keep the current single-project template until complexity justifies a project split. Boundaries may be expressed with interfaces and folders first; avoid speculative Clean Architecture scaffolding.

## Media execution decisions
- yt-dlp is the primary downloader and audio extractor. FFmpeg is a runtime dependency for stream merging and audio extraction/conversion.
- Source selection uses `--format worstvideo+bestaudio`: request the lowest-quality available video stream and the highest-quality available audio-only stream. yt-dlp/FFmpeg may merge them as an intermediate; Myout extracts and retains only the final MP3. Do not downgrade audio to `worstaudio` and do not silently fall back to a different quality combination.
- Stage 07's `worstaudio` selector was a regression because it reduced audio source quality. Stage 08 corrects the selection policy; Stage 07 measurements are historical only.
- Verify NuGet package contents and Linux binary availability before adopting wrappers; a managed wrapper does not prove native executables are bundled.
- Use fixed executable paths and argument lists. Do not invoke a shell. Capture bounded stdout/stderr, redact user data, enforce timeout/cancellation, and dispose child processes reliably.
- Do not buffer an unbounded video in application memory. Use private temporary files and bounded disk usage appropriate to the homelab.
- Support one video per request. Reject playlists and non-YouTube hosts.
- Use opaque identifiers and generated filenames; never use a remote title as a path.
- Keep temporary artifacts outside the web root and serve them through the application download endpoint.
- Default retention is 12 hours, configurable but never greater than 12 hours.

## Implemented media and artifact behavior
Stage 02 uses the official yt-dlp Linux executable and Deno at configured paths; Linux x64 FFmpeg/FFprobe binaries are supplied by the conditional `DevEnvy.FFmpeg.Binaries.LGPLv2.Runtime.linux-x64` package.

Stage 03 implements the artifact lifecycle in the existing single project. `IArtifactJobService` adapts `IMediaExtractionService` into Pending, Processing, Completed, Failed and Expired states. `ArtifactStore` stores MP3s and atomic JSON metadata under the configured absolute storage directory. IDs and filenames are generated server-side. The hosted cleanup service reconciles metadata at startup, removes abandoned output, and periodically deletes expired artifacts. Download streams hold a lease so cleanup waits until active transfers close. No database or external storage is used.

## Docker and ingress
- Stage 04 builds the Linux x64 application image using a multi-stage Dockerfile and keeps the Myout process non-root.
- Stage 05 documents a manually operated Compose topology with Myout built from the repository Git URL and a separate Cloudflared service.
- Cloudflare terminates public HTTPS; the internal origin connection uses HTTP on the private Docker network. Do not publish Myout's container port.
- Do not trust arbitrary forwarded headers. Only configure proxy behavior if the actual tunnel topology requires it and the trusted proxy/network can be constrained.

## Legal and acceptable use
The UI states that the user is responsible for having the rights or permission to download content and complying with applicable law and platform terms. Do not implement circumvention of DRM, access controls, or restrictions.
