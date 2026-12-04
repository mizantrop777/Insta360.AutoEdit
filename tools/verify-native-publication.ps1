param([Parameter(Mandatory=$true)][string]$PublicationDirectory)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($PublicationDirectory)
$paths = @((Join-Path $root 'Insta360.AutoEdit.Desktop.exe'),(Join-Path $root 'runtime/meishe/studio-exporter-service.exe'))
foreach ($path in $paths) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing native component: $path" }
    $bytes = [IO.File]::ReadAllBytes($path)
    if ($bytes.Length -lt 256 -or [BitConverter]::ToUInt16($bytes,0) -ne 0x5a4d) { throw "Invalid PE image: $path" }
    $pe = [BitConverter]::ToInt32($bytes,60)
    if ([BitConverter]::ToUInt32($bytes,$pe) -ne 0x4550 -or [BitConverter]::ToUInt16($bytes,$pe+4) -ne 0x8664) { throw "Expected x64 PE: $path" }
    $optional = $pe + 24
    if ([BitConverter]::ToUInt16($bytes,$optional) -ne 0x20b) { throw "Expected PE32+: $path" }
    $cli = $optional + 112 + 14*8
    if ([BitConverter]::ToUInt32($bytes,$cli) -ne 0 -or [BitConverter]::ToUInt32($bytes,$cli+4) -ne 0) { throw "Managed CLR entry found: $path" }
    Write-Output "PASS native x64 PE, no CLR directory: $path"
}
$managed = @(Get-ChildItem -LiteralPath $root -File -Filter 'Insta360.AutoEdit.*.dll')
if ($managed.Count) { throw 'Own managed DLLs found in native publication root.' }
$notices = Join-Path $root 'ThirdPartyNotices/Newtonsoft.Json-SOURCE.md'
if (!(Test-Path -LiteralPath $notices)) { throw 'Missing Json.NET source/profile notice.' }
foreach ($relative in @('Insta360CvBridge.dll','sdk-worker/Insta360SdkBridge.dll','sdk-worker/Insta360SdkWorker.exe','runtime/mediasdk/bin/Insta360SdkPreviewStream.exe')) {
    if (!(Test-Path -LiteralPath (Join-Path $root $relative) -PathType Leaf)) { throw "Missing native bridge output: $relative" }
}
foreach ($name in @('Insta360MediaBridge.dll','Insta360MnnBridge.dll','MNN.dll')) {
    if (Test-Path -LiteralPath (Join-Path $root $name)) { throw "Unexpected dynamic library in static AOT publication: $name" }
}
$workerBridge = Join-Path $root 'runtime/meishe/Insta360MediaBridge.dll'
if (Test-Path -LiteralPath $workerBridge) { throw "Unexpected dynamic MediaBridge in Native AOT Meishe worker: $workerBridge" }
Write-Output 'PASS Meishe worker layout: no dynamic MediaBridge'
if (!(Test-Path -LiteralPath (Join-Path $root 'runtime/mediasdk/bin/MediaSDK.dll') -PathType Leaf)) { throw 'Missing application-local MediaSDK.dll.' }
& (Join-Path $PSScriptRoot 'verify-models.ps1') -ModelDirectory (Join-Path $root 'models')
foreach ($relative in @('runtime/meishe-sdk/NvEffectSdkCore.dll','runtime/meishe-sdk/meishesdk.lic','runtime/meishe-sdk/msvcp140.dll','runtime/meishe-sdk/vcruntime140.dll','runtime/meishe-sdk/vcruntime140_1.dll','assets/auto_frame/wavebeat_5292e734.FP16.ins','assets/auto_frame/Rocker Trap.mp3')) {
    $file = Join-Path $root $relative
    if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0) { throw "Missing or empty publication asset: $relative" }
}
Write-Output 'PASS native desktop/worker packaging, static bridge layout and Json.NET notices'
