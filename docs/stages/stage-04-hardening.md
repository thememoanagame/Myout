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
