[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$MediaSdkDirectory, [string]$ModelDirectory)
$ErrorActionPreference='Stop'
$repository=Split-Path $PSScriptRoot -Parent
$source=Join-Path ([IO.Path]::GetFullPath($MediaSdkDirectory)) 'bin'
if (!(Test-Path -LiteralPath (Join-Path $source 'MediaSDK.dll'))) { throw 'MediaSDK bin/MediaSDK.dll is missing.' }
$destination=Join-Path $repository 'runtime/mediasdk/bin'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
Get-ChildItem -LiteralPath $source | Where-Object {$_.Extension -notin @('.pdb','.lib','.exp')} | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination $destination -Recurse -Force
}
if ($ModelDirectory) {
    $models=Join-Path $repository 'runtime/models'
    New-Item -ItemType Directory -Path $models -Force | Out-Null
    Get-ChildItem -LiteralPath $ModelDirectory -File | Where-Object {$_.Extension -in @('.ins','.mnn','.param','.bin')} | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $models -Force
    }
}
Write-Output "Prepared application-local runtime: $destination"
