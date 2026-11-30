# Myout development plan

Myout is a self-hosted Blazor Server YouTube-audio downloader. This documentation is the source of truth for staged implementation and local coding-agent work.

## Read order
1. `../AGENTS.md` — rules for every agent.
2. `architecture.md` — product boundaries and target architecture.
3. The requested `stages/stage-NN-*.md` — scope and acceptance criteria.
4. The relevant agent skill under `../.agents`, `../.github`, or `../.agent`.

## Stage sequence

| Stage | Goal | Status |
|---|---|---|
| 01 | Initial user interface: URL entry, validation feedback, responsive experience; no downloader yet | Complete |
| 02 | Application contract and safe yt-dlp/FFmpeg execution on Linux | Complete |
| 03 | Audio artifact lifecycle, download response, 12-hour retention and cleanup | Complete |
| 04 | Operational hardening: limits, concurrency, cancellation, SSRF/process/filesystem safeguards | Planned |
| 05 | Docker image and production container configuration for home-server deployment | Planned |
| 06 | Automated end-to-end verification, operational documentation and Cloudflare Tunnel deployment guidance | Planned |

## Working agreement
- Request and implement one stage at a time.
- The agent must read current code before editing; stage docs do not authorize replacing unrelated template code.
- A stage is complete only when all its acceptance criteria pass and its verification evidence is reported.
- After implementation, review the pushed `main` branch against the stage document before starting the next stage.
- Keep documentation in en-US for now.
