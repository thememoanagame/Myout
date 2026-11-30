# Stage 06 — End-to-end verification and public deployment guide

## Goal
Complete deployment readiness and document a safe Cloudflare Tunnel exposure workflow.

## Scope
- Add automated integration/E2E coverage for URL submission, validation, job processing, download, expiry and error paths.
- Add CI build/test validation if absent, without making optional tooling a blocker.
- Document Cloudflare Tunnel configuration using a named tunnel and private Docker network/service target; do not expose the container port directly to the public internet.
- Document trusted forwarded headers, HTTPS behavior, request/body/time limits, Cloudflare Access optional protection and origin reachability.
- Provide a complete environment-variable reference, compose example, update/rollback procedure, logs/health checks, storage monitoring and troubleshooting.
- Verify the application remains safe under concurrent usage and restarts.

## Acceptance criteria
- A clean deployment from documented instructions succeeds on Linux Docker.
- End-to-end tests pass and demonstrate the full lifecycle, including deletion within 12 hours.
- Tunnel routes only to the intended service; no direct public origin port is required.
- Documentation clearly explains legal-use responsibility, limitations, resource defaults and operational maintenance.
