---
name: myout-development
description: Repository-specific workflow for implementing Myout staged development tasks.
---

# Myout development

- Read `AGENTS.md`, `docs/README.md`, `docs/architecture.md`, and the requested stage before editing.
- Implement only that stage and its acceptance criteria.
- Preserve the existing .NET 11 Blazor Interactive Server template.
- Verify NuGet/native binary Linux compatibility instead of assuming a package bundles executables.
- Never interpolate user input into shell commands; use safe process argument APIs.
- Never buffer unbounded video in memory; use bounded temporary storage or streaming.
- Keep artifacts private, use opaque IDs, and enforce a hard 12-hour retention ceiling.
- Run relevant tests and build; report evidence honestly.
