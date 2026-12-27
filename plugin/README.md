# Dalamud plugin source

This directory contains the Dalamud API 15 / .NET 10 plugin project.

- `Plugin.cs`: registers the `/dresser` command and lazily starts the local service.
- `DresserData.cs`: reads the player's dresser and armoire data.
- `StaticData.cs`: prepares item, outfit, cabinet, dye and icon data.
- `WebServer.cs`: serves the bundled web page and local JSON/icon endpoints.
- `WinApi.cs`: Windows process-memory APIs.
- `ffxiv-dresser-analyze-plugin.csproj`: plugin SDK, metadata and embedded web resource configuration.

Build the web project first. The plugin project embeds `../web/dist/index.html` as `ffxiv-dresser-analyze.web`.
