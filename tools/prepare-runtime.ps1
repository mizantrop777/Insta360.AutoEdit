[CmdletBinding()]
param([string]$MediaSdkDirectory, [string]$ModelDirectory, [string]$DependenciesRoot)
$ErrorActionPreference='Stop'
$repository=Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'resolve-native-dependencies.ps1')
$dependencies = Resolve-AutoEditDependenciesRoot -Repository $repository -DependenciesRoot $DependenciesRoot
$MediaSdkDirectory = Resolve-AutoEditMediaSdkRoot -DependenciesRoot $dependencies -SdkRoot $MediaSdkDirectory
Write-Output "MediaSDK package: $MediaSdkDirectory"
$source=Join-Path ([IO.Path]::GetFullPath($MediaSdkDirectory)) 'bin'
if (!(Test-Path -LiteralPath (Join-Path $source 'MediaSDK.dll'))) { throw 'MediaSDK bin/MediaSDK.dll is missing.' }
$destination=Join-Path $dependencies 'runtime/mediasdk/bin'
# Normal build uses the SDK in-place.
if ([IO.Path]::GetFullPath($source) -ne [IO.Path]::GetFullPath($destination)) {
    throw 'Do not mix SDK versions. Populate runtime/mediasdk with include, lib and bin from a single package before running this script.'
}
if ($ModelDirectory) {
    $models=Join-Path $dependencies 'runtime/models'
    New-Item -ItemType Directory -Path $models -Force | Out-Null
    $names = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'required-models.txt') | Where-Object { $_.Trim() }) + 'wavebeat_5292e734.FP16.ins'
    foreach ($name in $names) {
        $inputFile = Join-Path $ModelDirectory $name
        $outputFile = Join-Path $models $name
        if (!(Test-Path -LiteralPath $inputFile -PathType Leaf)) { throw "Missing source model: $inputFile" }
        if (Test-Path -LiteralPath $outputFile) {
            if ((Get-FileHash -LiteralPath $inputFile).Hash -ne (Get-FileHash -LiteralPath $outputFile).Hash) { throw "Existing model differs: $outputFile" }
        } else { Copy-Item -LiteralPath $inputFile -Destination $outputFile }
    }
}
& (Join-Path $PSScriptRoot 'verify-runtime-assets.ps1') -RuntimeDirectory (Join-Path $dependencies 'runtime')
Write-Output "Prepared application-local runtime: $destination"
