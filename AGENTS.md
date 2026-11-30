# Myout — Agent Instructions

## Project purpose
Myout is a personal-use Blazor Server application for a home lab. It accepts a YouTube video URL, extracts audio with yt-dlp and FFmpeg when required, stores the MP3 temporarily on local disk, and serves it for download. The target is a single Linux Docker host exposed through a separate Cloudflare Tunnel container.

## Mandatory workflow
1. Read `docs/README.md`, `docs/architecture.md`, the target stage document, and this file before changing code.
2. Implement only the requested stage. Do not anticipate later stages or broaden scope.
3. Inspect the existing solution and preserve the working Blazor template unless a stage explicitly requires a change.
4. Use .NET 11 and the pinned SDK in `global.json`; preserve nullable reference types and implicit usings.
5. Prefer small, cohesive changes and async APIs. Avoid speculative abstractions.
6. Automated test projects and suites are not required and must not be added unless the user explicitly changes this decision.
7. Build and functionally validate in a Linux Docker environment where applicable. Report exact commands and observed outcomes; never claim an unperformed validation.
8. Update stage status only when its acceptance criteria are demonstrably met.

## Product and operational constraints
- This is personal homelab software, not a commercial product or production SaaS. Prefer pragmatic, low-maintenance solutions.
- Accept only valid YouTube video URLs; do not accept arbitrary remote URLs or playlist/channel URLs.
- Treat submitted URLs and metadata as untrusted input.
- Never construct shell command strings from user input. Invoke processes with argument-safe APIs such as `ProcessStartInfo.ArgumentList`, fixed executable paths, timeout and cancellation.
- Do not expose arbitrary filesystem paths, process output, stack traces, or internal server details to clients.
- Run the Myout application and yt-dlp/FFmpeg as a dedicated non-root user inside its container.
- Cloudflared is a separate service and is explicitly configured to run as `root` in the homelab Compose deployment.
- Downloaded files are temporary artifacts, not a permanent media library. Retention must never exceed 12 hours; cleanup must survive application restarts.
- Do not buffer an unbounded video in application memory. Use private temporary files and practical disk bounds.
- Use generated opaque job/file identifiers; never use a remote title as a filesystem path.
- Prevent path traversal and symlink escapes in artifact storage.
- Do not add authentication, accounts, databases, queues, external storage, multi-instance support, or distributed infrastructure unless explicitly requested.
- Do not commit secrets, Cloudflare tunnel tokens, cookies, browser profiles, downloaded media, local env files, or generated binaries.
- The Cloudflare token belongs in its own ignored env file using `TUNNEL_TOKEN=<token>`, protected by host file permissions `0600`. Never mix it with Myout's optional `.env`.

## Implementation style
- Keep UI, application orchestration, and infrastructure/process execution separated through small explicit boundaries.
- Keep the Blazor UI responsive; run media processes asynchronously.
- Use validated options for settings that are actually needed.
- Use structured logging and redact sensitive URL query values and secrets.
- Do not add NuGet dependencies without explaining why and checking Linux compatibility, maintenance and license.
- Pin Docker base image and external media-tool versions where practical.
- No CI/CD, automated deployment, Watchtower, Portainer, Terraform, Ansible, systemd install/uninstall scripts, or monitoring stack unless explicitly requested.

## Stage discipline
The stage prompt is the scope contract. If a requirement is ambiguous, document the concern and choose the smallest practical implementation. At completion, report changed files, decisions, exact commands run, build/functional verification results, limitations and deferred work.
