# Vendored dependencies

- `Raccoom.Xml` - RSS/OPML source project targeting .NET 10; retains its upstream identity.
- `WindowsAPICodePack` - existing assemblies copied beside the application for taskbar support.

JSON support comes from the `CompuMaster.Jayrock.Json` NuGet package, the .NET Standard
port of Jayrock. The old Framework-only binaries were removed because their JSON
exporter depends on `System.Web.UI.Control`, unavailable in modern .NET.

New dependencies should normally use NuGet; the repository package cache is configured
in `NuGet.Config`.