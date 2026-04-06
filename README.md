# Parental Control

A comprehensive parental control application that blocks adult/pornographic content by
managing the system hosts file and performing URL pattern analysis.

## Features

- **Comprehensive Adult Domain Blocklist** – 300+ domains across 9 categories built-in,
  with support for importing external lists (e.g. uBlock Origin format)
- **Content-Based Filtering** – Keyword detection, regex pattern matching, subdomain blocking,
  leet-speak de-obfuscation, and bypass-attempt detection
- **Enhanced Hosts-File Manager** – Wildcard domain support, automatic `www.` variants,
  backup-before-write, atomic section management
- **Blocking Reports** – Logs every blocked attempt with timestamp, category and reason;
  generates human-readable or JSON reports; tracks top offenders over time
- **Category Management** – Enable/disable individual blocking categories at runtime
- **External Blocklist Import** – Merge any text-format blocklist (one domain per line)
  into a named category

## Project Structure

```
ParentalControl.sln
└── src/
    ├── ParentalControl.Core/        # Shared library (services, models)
    │   ├── Models/
    │   │   ├── BlockedAttempt.cs
    │   │   └── BlocklistCategory.cs
    │   └── Services/
    │       ├── BlocklistManager.cs       # Category-based blocklist management
    │       ├── ContentAnalyzer.cs        # URL/keyword analysis
    │       ├── EnhancedHostsFileManager.cs # Hosts-file writer with wildcard support
    │       └── BlockingReport.cs         # Logging & statistics
    ├── ParentalControlService/      # .NET Worker Service (runs as Windows/Linux service)
    │   ├── Program.cs
    │   └── ParentalControlWorker.cs
    ├── ParentalControlUI/           # Interactive console management UI
    │   └── Program.cs
    └── ParentalControl.Tests/       # xUnit test suite
```

## Requirements

- .NET 8.0 SDK or later
- **Administrator / root privileges** (required to write to the system hosts file)

## Build

```bash
dotnet build
```

## Run Tests

```bash
dotnet test
```

## Usage

### Management UI (interactive console)

```bash
# Linux / macOS (requires sudo for hosts-file changes)
sudo dotnet run --project src/ParentalControlUI

# Windows (run in an Administrator terminal)
dotnet run --project src/ParentalControlUI
```

The UI provides menus for:

| Option | Description |
|--------|-------------|
| 1 | View statistics (domain counts, blocked attempts, top blocked sites) |
| 2 | Add or remove individual domains |
| 3 | Test any URL – see whether it would be blocked and why |
| 4 | View blocked-attempt history |
| 5 | Generate and optionally export a text report |
| 6 | Enable / disable blocking categories |
| 7 | Import an external blocklist file |

### Background Service

The `ParentalControlService` project runs as a background service (Windows Service or
`systemd` unit). It applies the blocklist on startup and re-verifies the hosts file
every 60 seconds.

**Windows – install as a service**

```powershell
sc create ParentalControlService binPath="C:\path\to\ParentalControlService.exe"
sc start ParentalControlService
```

**Linux – run with systemd**

```ini
# /etc/systemd/system/parental-control.service
[Unit]
Description=Parental Control Service

[Service]
ExecStart=/usr/bin/dotnet /opt/parental-control/ParentalControlService.dll
Restart=always

[Install]
WantedBy=multi-user.target
```

## Adding More Domains

You can import any text-format blocklist (e.g. from
[Dan Pollock's hosts file](https://someonewhocares.org/hosts/) or community lists):

```bash
dotnet run --project src/ParentalControlUI
# Choose option 7 → import blocklist
```

## Blocking Categories

| Category | Description |
|----------|-------------|
| Adult Video | Video streaming and hosting sites |
| Adult Social / OnlyFans | Creator platforms |
| Live Adult Cams | Webcam sites |
| Escort Services | Escort and adult advertising |
| Adult Forums | Community and discussion forums |
| Sex Shops | Online adult retailers |
| Adult Dating | Hookup and adult dating apps |
| Hentai / Anime Adult | Animated adult content |
| Adult Content Misc | Studios, magazines, miscellaneous |
