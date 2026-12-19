# Regression checks

Run on Windows with the .NET 10 SDK:

```bat
dotnet run --project tests/NeoTransmission.Tests -c Release
```

This dependency-free test runner exits with a nonzero code on failure. It covers:

- Creation of the main window, settings dialog and About dialog, including embedded resources.
- Opening/reopening the log window, receiving background entries and hit testing every log cell.
- Loading satellite assemblies and switching English/Russian in both directions.
- Preservation of torrent display values and the decimal point when changing language.
- JSON settings round trips and Windows/Unix path handling.
- Offline DB-IP country and flag lookups for IPv4 and IPv6.
- A request through the application HTTP client to a temporary loopback server.

Set `NEOTRANSMISSION_TEST_DBIP_DOWNLOAD=1` to also download and verify the
current public DB-IP Country Lite release in a temporary directory.

Tests use settings in memory and never load or save the user's configuration or contact
their Transmission server. They require an interactive Windows desktop for WinForms.
