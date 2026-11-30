---
name: myout-development
description: Stage-aware implementation workflow for the Myout Blazor Server YouTube audio application.
---

# Myout development

Before coding, read root `AGENTS.md`, `docs/README.md`, `docs/architecture.md`, and the requested stage document. Inspect existing code and preserve the template. Stay strictly within stage scope. Keep presentation, application orchestration and infrastructure concerns separated. Verify Linux binary/package support, use safe process argument APIs, enforce cancellation/timeouts and bounded resources, never buffer unbounded media, keep artifacts outside web root with opaque IDs, and never exceed 12-hour retention. Add focused tests, run build/tests, and report exact evidence and deferred items.
