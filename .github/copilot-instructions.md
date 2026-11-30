# GitHub Copilot instructions

Read and follow the repository root `AGENTS.md` before making changes. For any staged task, also read `docs/README.md`, `docs/architecture.md`, and the exact stage document under `docs/stages`.

Implement only the requested stage. Preserve the .NET 11 Blazor Interactive Server template and existing conventions. Never introduce yt-dlp/FFmpeg, filesystem storage, Docker or deployment work before its designated stage. Follow all security requirements in `AGENTS.md`, especially argument-safe process execution, strict YouTube URL validation, bounded media handling, private temporary storage, opaque identifiers and maximum 12-hour retention.

Do not claim tests/builds passed unless executed. Report changed files, decisions, exact commands/results, and deferred work.
