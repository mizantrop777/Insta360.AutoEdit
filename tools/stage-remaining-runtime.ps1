[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$files = @(
    @{ Source = 'InstaSDK/NvEffectSdkCore.dll'; Destination = 'runtime/meishe-sdk/NvEffectSdkCore.dll' }
    @{ Source = 'InstaSDK/meishesdk.lic'; Destination = 'runtime/meishe-sdk/meishesdk.lic' }
    @{ Source = 'InstaSDK/msvcp140.dll'; Destination = 'runtime/meishe-sdk/msvcp140.dll' }
    @{ Source = 'InstaSDK/vcruntime140.dll'; Destination = 'runtime/meishe-sdk/vcruntime140.dll' }
    @{ Source = 'InstaSDK/vcruntime140_1.dll'; Destination = 'runtime/meishe-sdk/vcruntime140_1.dll' }
    @{ Source = 'Insta360.AutoEdit.FrontendRuntime/Assets/auto_frame/wavebeat_5292e734.FP16.ins'; Destination = 'runtime/models/wavebeat_5292e734.FP16.ins' }
    @{ Source = 'Insta360.AutoEdit.FrontendRuntime/Assets/auto_frame/Rocker Trap.mp3'; Destination = 'runtime/assets/auto_frame/Rocker Trap.mp3' }
)
# Preflight every file before copying. Never replace a different local binary.
foreach ($entry in $files) {
    $source = Join-Path $repository $entry.Source
    $destination = Join-Path $repository $entry.Destination
    if (!(Test-Path -LiteralPath $source -PathType Leaf)) { throw "Missing source: $source" }
    if ((Test-Path -LiteralPath $destination) -and
        ((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $destination).Hash)) {
        throw "Existing runtime file differs; compare manually: $destination"
    }
}
foreach ($entry in $files) {
    $source = Join-Path $repository $entry.Source
    $destination = Join-Path $repository $entry.Destination
    New-Item -ItemType Directory -Path (Split-Path $destination -Parent) -Force | Out-Null
    if (!(Test-Path -LiteralPath $destination)) {
        Copy-Item -LiteralPath $source -Destination $destination
    }
    $hash = (Get-FileHash -LiteralPath $source).Hash
    if ($hash -ne (Get-FileHash -LiteralPath $destination).Hash) { throw "Hash mismatch: $destination" }
    Write-Output ("OK {0} {1}" -f $entry.Destination,$hash)
}
Write-Output 'PASS: 7 remaining assets copied and verified. Original tracked files retained.'
