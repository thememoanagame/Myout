# Stage 06 — Homelab functional verification and operating notes

## Goal
Verify the manually deployed Myout + Cloudflare Tunnel Compose setup and document only the operational details needed for personal homelab use.

## Scope
- Follow the Stage 05 instructions on a Linux Docker host or equivalent Linux-container environment.
- Verify Myout builds from the configured Git URL and starts with its persistent artifact volume.
- Verify Cloudflared starts as root and reads the token from its separate restricted env file.
- Verify Cloudflared can reach Myout through the private Docker network.
- Verify the public hostname routes through the named tunnel to the Myout internal HTTP service.
- Verify a real URL submission, MP3 download, artifact retention and cleanup after restart.
- Document the minimum useful commands for status, logs, rebuild/update, restart and shutdown.
- Document common issues: incorrect token env file format/permissions, Docker network or service DNS errors, volume ownership, yt-dlp/FFmpeg runtime issues, and tunnel ingress target mismatch.

## Acceptance criteria
- A clean manual deployment succeeds using the documented Compose example.
- Myout is not exposed through a published host port.
- The tunnel reaches Myout over the private Docker network.
- A real MP3 extraction and download succeeds through the public tunnel hostname.
- Artifact storage and Stage 03 cleanup continue working after container restart.
- All verification claims include the actual commands and observed results.

## Explicitly out of scope
- Automated end-to-end test suites or test projects.
- CI/CD or automated deployment.
- systemd service/unit generation or installation scripts.
- Enterprise monitoring, alerting, rate limiting, WAF configuration, or production-readiness certification.
- Automatic upgrades or unattended deployment.
