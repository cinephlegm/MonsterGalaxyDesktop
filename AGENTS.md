# Engineering rules

Build the real Windows 11 x64 WPF client using .NET 10, WebView2 Evergreen, SQLite and MVVM. Core must remain independent of WPF, browser and storage implementations. Use nullable types, cancellation and explicit disposal. Pin SDK and dependencies. Keep documentation and requirement statuses truthful.

Never automate gameplay, scrape authenticated data, replay private requests, modify remote content, expose native host objects or web messaging, disable sandbox/TLS checks, store passwords, extract cookies, send telemetry, or redistribute game assets. Treat remote content as untrusted. Validate exact HTTPS origins and distinguish navigation from subresources. Keep personal data and machine details out of Git.

Use one browser environment and primary view. No artificial GPU workload, unsupported flags or performance claims. Hardware detection is not GPU rendering verification. Measure before optimizing. Use bounded recovery and monitoring.

Before each milestone commit: build, run relevant tests, review staged changes and scan for secrets. Commit and attempt to push each functional milestone before starting the next. Use short simple English commit messages without prefixes, emojis or unsupported claims. Never force push, rewrite published history, delete branches/tags or overwrite unrelated work. Verify authenticated owner and remote. If pushing is blocked retain local commits and document it.

Repository: cinephlegm/MonsterGalaxyDesktop, public, main. Check existence before creation. Enable available secret scanning, push protection and Dependabot. Never bypass protection. Release verified binaries only through GitHub Releases. Use semantic versions and concise factual release notes. Never choose a project license without owner approval. Do not commit profiles, databases, settings, logs, hardware details, temporary/build files, credentials or unlicensed assets.

Definition of done: functional build and launch, website loaded, native security boundaries tested, local collection and exports usable, settings/window persistence verified, automated tests run, artifacts packaged and hashed, limitations and manual account/GPU/performance verification explicitly recorded. No placeholders represented as completed features. Use PASS, FAIL, PARTIAL, BLOCKED or NOT APPLICABLE with evidence for every requirement.
