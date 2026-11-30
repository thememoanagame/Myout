# Stage 01 — Initial download interface

## Goal
Replace the default template landing experience with a polished, responsive Myout interface where a visitor can paste a single YouTube video URL and submit it. This stage is UI-only: no yt-dlp, FFmpeg, process execution, file creation, background jobs, or download endpoint.

## Read first
- `AGENTS.md`
- `docs/README.md`
- `docs/architecture.md`
- Existing Blazor components and styles under `src/Myout`

## Scope
- Keep the existing .NET 11 Blazor Web App / Interactive Server template and current solution structure.
- Build a focused single-page experience branded **Myout**.
- Provide a URL input, submit action, clear label/help text, and client/server-side form validation as appropriate.
- Accept only an absolute HTTPS URL whose host is exactly `youtube.com`, `www.youtube.com`, `m.youtube.com`, or `youtu.be`; require a recognizable single-video route/id. Reject playlists, channels, shorts only if the implementation cannot reliably identify the video id (otherwise a short is still a single video), arbitrary hosts, credentials in URL, non-HTTPS schemes and malformed input.
- Validation is syntactic only. Do not make outbound HTTP requests to YouTube in this stage.
- After a valid submission, show a clear placeholder state such as “Download processing will be available in a later stage.” Do not simulate a successful download or fake progress.
- Include a concise responsibility notice: users must have rights/permission to download and comply with applicable laws and platform terms.
- Provide accessible labels, keyboard operation, visible focus, validation summaries/inline errors, and responsive layout for mobile and desktop.
- Use the existing styling approach unless there is a strong reason to introduce a dependency. Do not add UI libraries or packages for this stage.
- Keep components small and use the existing project conventions. Avoid adding unnecessary abstractions.

## Explicitly out of scope
- yt-dlp/FFmpeg packages or binaries.
- HTTP/API download handlers, job queues, progress polling, SignalR custom hubs.
- Filesystem storage, temporary media, cleanup services.
- Docker, Cloudflare, authentication, database, user accounts, configuration for media tools.
- Any claim that audio has been downloaded.

## Acceptance criteria
1. The default page presents a complete Myout URL-submission experience rather than template demo content.
2. Valid single-video URLs for the supported hosts are accepted; malformed URLs, other hosts, non-HTTPS URLs, playlist/channel URLs and empty input are rejected with useful messages.
3. A valid submission displays only the honest “not implemented yet” placeholder state.
4. The form is usable with keyboard and screen-reader semantics and adapts to narrow screens.
5. No downloader, process, filesystem, Docker or external-service implementation is introduced.
6. `dotnet build Myout.slnx` succeeds with the pinned SDK.
7. Manual verification steps and any automated tests are reported. Add tests only if a lightweight test seam fits the existing solution without expanding stage scope.

## Agent completion report
Report changed files, URL validation rules, accessibility/responsive decisions, exact build/test commands and results, and confirm explicitly that no media execution was added.
