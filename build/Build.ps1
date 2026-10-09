[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path $PSScriptRoot -Parent
& dotnet restore (Join-Path $repositoryRoot 'NeoTransmission.slnx') --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& dotnet msbuild (Join-Path $PSScriptRoot 'Build.proj') /nologo /m /v:minimal "/p:Configuration=$Configuration"
exit $LASTEXITCODE