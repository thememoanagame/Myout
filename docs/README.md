# Myout development plan

Myout is a personal, self-hosted Blazor Server YouTube-audio downloader. This documentation is the source of truth for staged implementation and local coding-agent work.

## Read order
1. `../AGENTS.md` — rules for every agent.
2. `architecture.md` — product boundaries and target architecture.
3. The requested `stages/stage-NN-*.md` — scope and acceptance criteria.
4. The relevant agent skill under `../.agents`, `../.github`, or `../.agent`.

## Stage sequence

| Stage | Goal | Status |
|---|---|---|
| 01 | Initial user interface: URL entry, validation feedback, responsive experience; no downloader yet | Complete |
| 02 | Application contract and yt-dlp/FFmpeg execution on Linux | Complete |
| 03 | Audio artifact lifecycle, browser download and 12-hour temporary retention | Complete |
| 04 | Build a Linux Docker image for homelab validation | Complete |
| 05 | Document a manually managed Docker Compose deployment with Myout and Cloudflare Tunnel | Complete |
| 06 | Functional homelab verification and concise operating documentation | Planned |
| 07 | Initial source-download optimization using the lowest-quality audio-only format | Superseded by Stage 08 |
| 08 | Correct source selection: worst available video stream + best available audio stream | Complete |

## Working agreement
- Request and implement one stage at a time.
- The agent must read current code before editing; stage docs do not authorize replacing unrelated template code.
- This is a personal-use homelab application, not a commercial or production SaaS product. Prefer the smallest practical implementation.
- Do not add automated test projects, test suites, CI/CD, deployment automation, monitoring stacks, or enterprise security controls unless explicitly requested.
- Validate changes through code inspection, build, and execution in Linux Docker where applicable.
- A stage is complete only when its stated acceptance criteria pass and actual verification evidence is reported.
- After implementation, review the pushed `main` branch against the stage document before starting the next stage.
- Keep documentation in en-US for now.
