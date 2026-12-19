# NeoTransmission

Windows desktop client for the Transmission RPC API, based on
[transmission-remote-dotnet](https://github.com/SoftDevDn/transmission-remote-dotnet).
The original commit history and author credits are preserved.

## Peer countries

NeoTransmission looks up IPv4 and IPv6 peer addresses locally using
[DB-IP IP to Country Lite](https://db-ip.com/db/download/ip-to-country-lite),
licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
The bundled December 2026 database is unmodified. The GeoIP update command
downloads the monthly edition over HTTPS without an account or API key.
Automatic updates can be enabled in local settings. Country estimates may
be inaccurate, especially for VPNs and proxies.

## Build

Install the .NET 10 SDK on Windows. Open `NeoTransmission.slnx` in Visual Studio 2026
or an IDE with .NET 10 support. All projects use the SDK format; the application
targets `net10.0-windows` and keeps its Windows Forms interface.

From the repository root on Windows:

```bat
build.cmd
build.cmd -Configuration Debug
```

Build scripts collect the application and version utility under
`artifacts/bin/<Configuration>/`. Run
`artifacts/bin/Release/NeoTransmission/NeoTransmission.exe`.
`build.sh` provides the same entry point for Git Bash on Windows. Native Linux
and macOS builds are not supported by the current Windows desktop project.
You can also compile with `dotnet build NeoTransmission.slnx -c Release`.

The published application requires the .NET 10 **Desktop Runtime** matching the
build machine architecture (normally x64). Distribute the entire output directory,
including DLLs, `.deps.json`, `.runtimeconfig.json` and language directories.
The EXE is a launcher; the managed application assembly is `NeoTransmission.dll`.

Run the regression checks with:

```bat
dotnet run --project tests/NeoTransmission.Tests -c Release
```

## Installer

After a Release build, compile the NSIS script from the repository root:

```bat
makensis build\Installer\Installer.nsi
```

The installer is written to `artifacts/installers/`. Pass `/DPORTABLE` to NSIS
to use the existing portable packaging mode. Both modes require the Desktop Runtime;
they do not bundle it. The legacy settings and
association registry keys remain unchanged for compatibility.

## Repository

- `src/` - application projects.
- `tests/` - executable regression checks for startup, localization, settings, paths and HTTP.
- `utils/` - developer tools, including the GetVersion project and localization scripts.
- `lib/` - vendored dependencies retained outside NuGet.
- `build/` - build orchestration and NSIS installer sources.
- `docs/` - development notes and original documentation.
- `packages/` - ignored NuGet package cache.
- `artifacts/` - ignored build output and local migration archives.

See [repository conventions](docs/RepositoryLayout.md) and the
[original README and credits](docs/LegacyReadme.txt).
The project is distributed under the [GPLv3 license](LICENSE).
