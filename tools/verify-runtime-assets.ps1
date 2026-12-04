param([Parameter(Mandatory=$true)][string]$RuntimeDirectory)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'verify-models.ps1') -ModelDirectory (Join-Path $RuntimeDirectory 'models')
$required = @('meishe-sdk/NvEffectSdkCore.dll','meishe-sdk/meishesdk.lic','meishe-sdk/msvcp140.dll','meishe-sdk/vcruntime140.dll','meishe-sdk/vcruntime140_1.dll','models/wavebeat_5292e734.FP16.ins','assets/auto_frame/Rocker Trap.mp3')
$missing = @($required | Where-Object {
    $file = Join-Path $RuntimeDirectory $_
    !(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0
})
if ($missing.Count) { throw ("Missing or empty runtime assets in {0}: {1}" -f $RuntimeDirectory, ($missing -join ', ')) }
Write-Output 'PASS runtime assets: Meishe SDK, WaveBeat and default music'
