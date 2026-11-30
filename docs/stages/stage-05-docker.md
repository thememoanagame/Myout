# Stage 05 — Linux Docker deployment

## Goal
Package Myout as a reproducible, non-root Linux container suitable for a home server.

## Scope
- Add a multi-stage Dockerfile using a pinned .NET 11 SDK build image and ASP.NET runtime image; target Linux x64 initially.
- Install or copy verified, pinned yt-dlp and FFmpeg executables with checksums/provenance. Ensure executable paths match application configuration.
- Run as a dedicated non-root user; use a minimal runtime image and avoid unnecessary packages.
- Configure a persistent mounted directory for temporary audio artifacts, health check, graceful shutdown and SIGTERM cancellation.
- Configure environment variables for URLs, limits, storage root and retention; do not bake secrets into image.
- Add compose example with resource limits, restart policy, volume mapping and no unnecessary published host port when Cloudflare Tunnel shares a Docker network.
- Document image build/run, volume permissions, upgrades, backup expectations (temporary files do not need backup), and troubleshooting.

## Acceptance criteria
- Image builds reproducibly and starts on Linux x64.
- Container runs as non-root and can execute yt-dlp/FFmpeg.
- End-to-end media extraction and download work inside container with mounted storage.
- Restart preserves cleanup correctness; SIGTERM shuts down gracefully.
- Health check succeeds and no secret is baked into image.
