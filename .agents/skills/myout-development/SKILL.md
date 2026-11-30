---
name: myout-development
description: Implement Myout stages consistently, respecting its Blazor Server, yt-dlp, temporary artifact and Docker architecture.
---

# Myout development skill

1. Read root `AGENTS.md`, `docs/README.md`, `docs/architecture.md`, and the exact requested stage.
2. Inspect the current branch and relevant implementation before editing.
3. Treat stage scope and acceptance criteria as binding; do not implement future stages.
4. Preserve .NET 11, the existing Blazor Interactive Server template and solution layout unless explicitly required.
5. Keep UI/application/media process/storage boundaries clear and testable.
6. For native tools, verify Linux binary packaging and provenance. Use argument lists, never shell interpolation; implement timeout, cancellation, bounded output and cleanup.
7. Never buffer unbounded media in RAM. Use private bounded temporary storage/streaming and opaque identifiers.
8. Do not expose server paths, process output, secrets or raw exception details.
9. Run build and relevant tests; report actual results, changed files, limitations and deferred work.
