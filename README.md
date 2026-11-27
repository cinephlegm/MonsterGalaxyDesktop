# Monster Galaxy Desktop
Unofficial Windows 11 x64 desktop companion for https://monstergalaxy.cc/. Not affiliated with the original creators or revival operator. The remote game remains authoritative. No game assets or dataset are redistributed. Project license awaits owner selection.

Built with .NET 10 WPF and WebView2 Evergreen. Core, Infrastructure, Graphics, Integrations and Desktop have separate responsibilities. Browser credentials stay in WebView2's supported profile storage.

Development: install .NET SDK 10.0.401 and WebView2 Evergreen, then run `dotnet restore`, `dotnet build -c Release` and `dotnet test -c Release`. Implementation and verification are in progress; consult the requirement ledger before relying on any feature.
