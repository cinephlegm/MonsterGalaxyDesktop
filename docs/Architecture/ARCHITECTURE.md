# Architecture
WPF native shell with MVVM state and injected services. Core contains validation and domain models. Infrastructure owns SQLite, atomic settings, backups and sanitized local logs. Graphics owns on-demand Windows diagnostics. Integrations contains user-initiated external navigation helpers. Desktop owns the single WebView2 environment and control and all presentation/lifecycle code.

Standard WebView2 avoids composition overhead. Native panels occupy separate layout space or hide the browser while shown, avoiding WPF airspace overlaps. No remote script modification, native bridge, messaging or private game integration. Browser profile is independent of local companion database/backups. All data stays local except original website traffic and explicit external browsing.
