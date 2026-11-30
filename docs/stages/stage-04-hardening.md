# Stage 04 — Linux Docker image for homelab validation

## Goal
Create a reproducible Linux Docker image for running Myout on the personal homelab. This stage replaces the previous production-hardening scope.

Myout is a personal-use application. Do not turn this stage into a production-readiness or enterprise-hardening project.

## Scope

### Dockerfile
- Add a multi-stage Dockerfile at the repository root.
- Use .NET 11 SDK and ASP.NET runtime images compatible with the pinned SDK and target framework.
- Target Linux x64 initially.
- Publish the existing Blazor application in Release mode.
- Install or copy the verified yt-dlp and Deno Linux executables at the configured paths, pin their versions, and verify downloads with checksums where available.
- Include the Linux FFmpeg/FFprobe runtime assets already supplied by the project package.
- Ensure executable permissions and paths match the current application configuration.
- Run the Myout application as a dedicated non-root user.
- Configure ASP.NET to listen on HTTP port 4200 inside the container. TLS termination is provided by Cloudflare Tunnel; do not require HTTPS redirection inside the container for the internal tunnel connection.
- Preserve the artifact storage path as a configurable persistent mount point, defaulting to `/var/lib/myout/artifacts`.
- Ensure SIGTERM and container shutdown allow the ASP.NET host and background cleanup service to stop gracefully.
- Add a suitable Docker health check only if it can be implemented with the runtime image without adding unnecessary packages or complexity.

### Image validation
- Build the image locally using Docker on Linux or Docker Desktop with Linux containers.
- Start the container as a non-root user with a mounted artifact directory.
- Verify the application starts, yt-dlp/deno/ffmpeg executables resolve, and a real public YouTube URL can be processed and downloaded.
- Verify artifact persistence across container restart and existing Stage 03 cleanup behavior.
- Record actual image build and functional validation commands/results.

## Acceptance criteria
- The repository Dockerfile builds a Linux x64 image successfully.
- The container runs Myout as a non-root user.
- yt-dlp, Deno, FFmpeg and FFprobe are executable inside the image.
- Myout listens on the expected internal HTTP port and can be reached from another container on a Docker network.
- A functional extraction and browser download succeeds inside the container.
- Artifact storage works through a mounted host directory.

## Explicitly out of scope
- Rate limiting, per-client quotas, advanced abuse prevention, production threat modeling, security headers audit, or enterprise hardening.
- Automated test projects or test suites.
- GitHub Actions, CI/CD, image registries, Watchtower, Portainer, Terraform, Ansible, or automatic deployment.
- Production Docker Compose deployment and Cloudflare Tunnel service configuration; those are Stage 05.
- systemd units or install/uninstall scripts.
- Authentication, databases, queues, distributed storage, or multi-instance support.

Keep the Dockerfile straightforward and maintainable. Do not change the working media extraction or artifact lifecycle unless a concrete Docker compatibility issue requires it.

## Implementation details

### Dockerfile structure
The root `Dockerfile` uses three stages targeting `linux/amd64` (`linux-x64`):

1. **`build` (`mcr.microsoft.com/dotnet/sdk:11.0.100`)**
   - Copies `global.json` and `src/Myout/Myout.csproj` and runs `dotnet restore src/Myout/Myout.csproj -p:RuntimeIdentifier=linux-x64 -p:SelfContained=false` to warm the NuGet layer cache including the conditional Linux x64 FFmpeg package.
   - Copies `src/Myout/` and runs `dotnet publish src/Myout/Myout.csproj -c Release -r linux-x64 --self-contained false -o /app/publish` (without `--no-restore` so `.NET 11` static web assets such as `_framework/blazor.web.js` are resolved with all `.razor` files present).
2. **`tools` (`mcr.microsoft.com/dotnet/sdk:11.0.100`)**
   - Installs `unzip` temporarily inside the build-only stage.
   - Downloads the pinned official `yt-dlp_linux` executable and `deno-x86_64-unknown-linux-gnu.zip` archive, verifies both against pinned SHA-256 checksums via `sha256sum -c -`, extracts `deno`, and applies mode `0755`.
3. **`runtime` (`mcr.microsoft.com/dotnet/aspnet:11.0.0`)**
   - Installs no additional `apt` packages.
   - Creates dedicated non-root group/user `myout` (UID `10001`, GID `10001`, home `/home/myout`, shell `/usr/sbin/nologin`) and creates `/var/lib/myout/artifacts` owned by `myout:myout` with mode `0700`.
   - Copies verified `yt-dlp` and `deno` binaries to `/usr/local/bin/` and copies the published application (including FFmpeg/FFprobe and shared libraries) to `/app/`.
   - Verifies `/app/ffmpeg` and `/app/ffprobe` permissions (`0755`) and `/app/wwwroot/_framework/blazor.web.js` at build time.
   - Clears `ASPNETCORE_HTTP_PORTS` (inherited as `8080` from the base image) and sets `ASPNETCORE_URLS=http://+:4200` with `EXPOSE 4200`.
   - Runs as `USER myout` with exec-form `ENTRYPOINT ["dotnet", "Myout.dll"]` so `dotnet` runs as PID 1 and handles Docker `SIGTERM` cleanly.

Additional supporting changes:
- `.dockerignore` excludes `.git`, `bin/`, `obj/`, `.env*`, `.tmp-*`, docs, and editor/agent directories from the build context.
- Removed unconditional `app.UseHttpsRedirection()` from `src/Myout/Program.cs` because Myout serves plain HTTP on port `4200` inside the private Docker network while Cloudflare Tunnel handles public TLS.
- No Docker `HEALTHCHECK` was added because `mcr.microsoft.com/dotnet/aspnet:11.0.0` does not include `curl` or `wget`, avoiding extra runtime packages and preserving runtime port overrides through `ASPNETCORE_URLS`.

### Base image versions
- SDK / build & tools stages: `mcr.microsoft.com/dotnet/sdk:11.0.100` (Ubuntu 26.04.1 LTS, matches `global.json` `11.0.100` with `rollForward: disable`)
- Runtime stage: `mcr.microsoft.com/dotnet/aspnet:11.0.0` (Ubuntu 26.04.1 LTS, ASP.NET Core `11.0.0`)

### Media executable versions and paths
- **yt-dlp:** `2026.11.23` (`yt-dlp_linux`, SHA-256 `249ddb058234276bc449b9cd9492aad9f133bda5923c61a9e39983ae114ef17d`) at `/usr/local/bin/yt-dlp` (`0755`)
- **Deno:** `2.9.8` (`deno-x86_64-unknown-linux-gnu.zip`, SHA-256 `e890975bc2549807bbcc0b584ffafda72cc7c93349dd99c80483dd784f6c4609`) at `/usr/local/bin/deno` (`0755`)
- **FFmpeg:** `9.0.2` (from `DevEnvy.FFmpeg.Binaries.LGPLv2.Runtime.linux-x64` `9.0.2.1800`) at `/app/ffmpeg` (`0755`)
- **FFprobe:** `9.0.2` (from `DevEnvy.FFmpeg.Binaries.LGPLv2.Runtime.linux-x64` `9.0.2.1800`) at `/app/ffprobe` (`0755`)

### Build and execution commands

Build the Linux x64 image:

```sh
docker build --platform linux/amd64 -t myout:stage04 .
```

Run on a private Docker network with persistent artifact storage and optional ASP.NET environment configuration (no host port published):

```sh
docker network create myout-net
docker volume create myout-artifacts
docker run -d \
  --name myout \
  --network myout-net \
  -v myout-artifacts:/var/lib/myout/artifacts \
  --env-file myout.env \
  myout:stage04
```

When mounting a Linux host directory instead of a Docker named volume, ensure the host directory is owned by UID/GID `10001:10001` (`chown 10001:10001 /path/to/artifacts`) so the non-root `myout` user can write and enforce `0700` permissions.

## Functional validation results

Validated on 2026-11-30 using Docker Desktop Linux containers (`linux/amd64`, Engine `29.9.2`):

1. **Image build:** `docker build --platform linux/amd64 --progress=plain -t myout:stage04 .` succeeded with 0 warnings and 0 errors (`linux/amd64`, ~739 MB uncompressed image size).
2. **Local solution build:** `dotnet build Myout.slnx` succeeded with 0 warnings and 0 errors.
3. **Non-root process & permissions:** Container ran PID 1 as `uid=10001(myout) gid=10001(myout)` executing `dotnet Myout.dll`; `/var/lib/myout/artifacts` had mode `0700` owned by `myout:myout`.
4. **Media executables verified inside runtime image:**
   - `/usr/local/bin/yt-dlp --version` -> `2026.11.23`
   - `/usr/local/bin/deno --version` -> `deno 2.9.8 (stable, release, x86_64-unknown-linux-gnu)`
   - `/app/ffmpeg -version` -> `ffmpeg version 9.0.2`
   - `/app/ffprobe -version` -> `ffprobe version 9.0.2`
5. **Internal HTTP port & peer-container network reachability:** Started `myout-stage04` on private network `myout-stage04-net` (`--network-alias myout`, no host port published) with `--env-file` setting `Artifacts__Retention=00:02:00` and `Artifacts__CleanupInterval=00:00:05`. Logs confirmed `Now listening on: http://[::]:4200` with no HTTPS redirection or port-override warnings. A peer container on `myout-stage04-net` received `HTTP 200` (`text/html; charset=utf-8`) from `http://myout:4200/`.
6. **Live Blazor UI extraction & browser download:** A headless Chromium container on `myout-stage04-net` loaded `http://myout:4200/` (Blazor SignalR WebSocket connected to `ws://myout:4200/_blazor`), submitted `https://www.youtube.com/watch?v=jNQXAC9IVRw`, transitioned to `Your MP3 is ready.`, and downloaded `/download/s-f4Y_ZWRma_BBHF3mtmsDMpqd3acNjSeQ4jf6RU8YE` (`HTTP 200`, `Content-Type: audio/mpeg`, `Content-Disposition: attachment; filename=myout-s-f4Y_ZWRma_BBHF3mtmsDMpqd3acNjSeQ4jf6RU8YE.mp3`, `331,052` bytes).
7. **FFprobe validation of downloaded MP3:** Running `/app/ffprobe` on the downloaded file confirmed `format_name=mp3`, `codec_name=mp3`, `sample_rate=48000`, `channels=2`, `duration=19.005542`, `size=331052`, `bit_rate=139349`.
8. **Restart persistence, reconciliation & expiry cleanup:** Storage contained artifact directory (`0700`) and metadata/MP3 files (`0600`) owned by `myout:myout`. After planting `orphan-dir/stale.tmp` and `stray.tmp` and running `docker restart myout-stage04`, startup reconciliation removed the stray files while preserving the valid artifact (`HTTP 200`, `331,052` bytes). After the configured 2-minute retention expired, periodic cleanup deleted the artifact and metadata, leaving `/var/lib/myout/artifacts` empty and returning `HTTP 404` on `/download/{id}`.
9. **Graceful SIGTERM shutdown:** `docker stop myout-stage04` exited cleanly in `1,079 ms` with `Status=exited`, `ExitCode=0`, and logged `Application is shutting down...` with no background service errors.

## Known limitations
- **Linux bind-mount ownership:** Because `ArtifactStore` and `MediaExtractionService` enforce Unix mode `0700` on `/var/lib/myout/artifacts`, a Linux host bind mount must be owned by UID/GID `10001:10001` (or use a Docker named volume, which inherits `10001:10001` from the image). Validation on Windows Docker Desktop used a Docker named volume for accurate Linux permission semantics.
- **Ephemeral Data Protection keys:** ASP.NET Core logs a startup warning that `/home/myout/.aspnet/DataProtection-Keys` is not persisted across container recreation. This is expected for a single-instance homelab container without authentication or persistent cookies.
- **External YouTube availability:** Live extraction depends on upstream YouTube availability and yt-dlp compatibility at runtime.
- **Deployment topology:** Docker Compose configuration and Cloudflare Tunnel setup remain Stage 05 scope.
