# Stage 04 — Resource, abuse and security hardening

## Goal
Harden the application before internet exposure through Cloudflare Tunnel.

## Scope
- Add validated strongly typed options for max video duration, maximum output bytes, process timeout, concurrent jobs, per-client rate limit, storage quota, cleanup cadence and retention.
- Enforce limits at application boundaries and during process execution; fail closed when storage is full.
- Add bounded concurrency and cancellation when a client disconnects or abandons a job.
- Validate exact YouTube hostnames and supported video routes; reject URL credentials, ports if not required, redirects to arbitrary hosts, playlists and unsupported URL forms.
- Protect against SSRF by never fetching arbitrary URLs and by constraining yt-dlp to the supported YouTube domain family and safe redirect behavior.
- Add security headers, safe error handling, request size limits, rate limiting and health/readiness endpoints.
- Ensure logs redact query strings, IP-sensitive data where appropriate, cookies and secrets.
- Review process permissions, executable permissions, filesystem permissions, symlink handling and cleanup race conditions.
- Document operational defaults and threat model.

## Acceptance criteria
- Automated tests demonstrate enforcement of every configured resource limit.
- Abuse tests cover bursts, concurrent jobs, invalid hosts, URL tricks, oversized output and storage exhaustion.
- No secrets, raw URLs with sensitive query parameters, stack traces or local paths leak to clients/logs.
- App remains responsive and recovers cleanly from process failure and cancellation.
