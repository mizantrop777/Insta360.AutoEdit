[CmdletBinding()]
param(
    [Parameter(Mandatory=$true,ParameterSetName='Archive')][string]$SourceArchive,
    [Parameter(Mandatory=$true,ParameterSetName='Directory')][string]$PublicationDirectory,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$SevenZipPath,
    [ValidateSet('Both','Zip','7z')][string]$Format='Both'
)
$ErrorActionPreference='Stop'
# Build a NEW distributable. Never modify the input publication or its data junction.
$output=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $output){throw 'OutputDirectory must be new; existing files are never removed or overwritten.'}
if($PSCmdlet.ParameterSetName -eq 'Directory') {
    $inputRoot=[IO.Path]::GetFullPath($PublicationDirectory)
    if($output.StartsWith($inputRoot.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)) {
        throw 'Output must be outside the publication directory to prevent nesting archives.'
    }
}
if(-not $SevenZipPath){
    $command=Get-Command 7z.exe -ErrorAction SilentlyContinue
    if($command){$SevenZipPath=$command.Source}
    elseif(Test-Path -LiteralPath "$env:ProgramFiles/7-Zip/7z.exe"){$SevenZipPath="$env:ProgramFiles/7-Zip/7z.exe"}
}
if($Format -ne 'Zip' -and (-not $SevenZipPath -or -not(Test-Path -LiteralPath $SevenZipPath))){throw '7-Zip is required for .7z; specify -SevenZipPath or use -Format Zip.'}
New-Item -ItemType Directory -Path $output | Out-Null
$stage=Join-Path $output 'Insta360.AutoEdit.Desktop'
New-Item -ItemType Directory -Path $stage | Out-Null
$removed=[Collections.Generic.List[object]]::new()
$kept=[Collections.Generic.List[object]]::new()
function Get-ExclusionReason([string]$relative){
    $name=$relative.Replace('\','/').TrimStart('/')
    if($name -match '(^|/)(data|\.git|\.vs|obj)/'){return 'user/generated state'}
    if($name -match '^libvlc/(win-x86|win-arm64)/'){return 'VLC for a different CPU architecture'}
    if($name -match '^runtimes/(win-x86|win-arm64|linux[^/]*|osx[^/]*)/'){return 'native runtime for a different platform'}
    if($name -match '\.(pdb|ilk|ipdb|iobj|exp|lib|log)$'){return 'symbols, build intermediates or logs'}
    if($name -match '^[^/]+\.(zip|7z|rar)$'){return 'existing archive inside publication'}
    if($name -match '^runtime/mediasdk/bin/(MediaSDKTest|RealTimeStitcherSDKTest)\.exe$'){return 'vendor example executable'}
    return $null
}
function Get-SafeDestination([string]$relative){
    if([IO.Path]::IsPathRooted($relative)){throw "Rooted archive entry: $relative"}
    $path=[IO.Path]::GetFullPath((Join-Path $stage $relative))
    if(-not $path.StartsWith($stage+'\',[StringComparison]::OrdinalIgnoreCase)){throw "Entry outside stage: $relative"}
    return $path
}
function Add-PayloadFile([string]$relative,[long]$length,[scriptblock]$copy){
    $relative=$relative.Replace('\','/')
    $reason=Get-ExclusionReason $relative
    if($reason){$removed.Add(@{path=$relative;bytes=$length;reason=$reason});return}
    $destination=Get-SafeDestination $relative
    New-Item -ItemType Directory -Path (Split-Path $destination -Parent) -Force | Out-Null
    & $copy $destination
    $kept.Add(@{path=$relative;bytes=$length;sha256=(Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash})
}
if($PSCmdlet.ParameterSetName -eq 'Archive'){
    $source=[IO.Path]::GetFullPath($SourceArchive)
    $zip=[IO.Compression.ZipFile]::OpenRead($source)
    try {
        foreach($entry in $zip.Entries){
            if(-not $entry.Name){continue}
            Add-PayloadFile $entry.FullName $entry.Length {
                param($destination)
                $reader=$entry.Open();$writer=[IO.File]::Open($destination,[IO.FileMode]::CreateNew)
                try{$reader.CopyTo($writer)}finally{$writer.Dispose();$reader.Dispose()}
            }
        }
    }finally{$zip.Dispose()}
}else{
    $source=$inputRoot
    foreach($file in Get-ChildItem -LiteralPath $source -Recurse -File){
        $relative=[IO.Path]::GetRelativePath($source,$file.FullName)
        Add-PayloadFile $relative $file.Length {param($destination)Copy-Item -LiteralPath $file.FullName -Destination $destination}
    }
}
$required=@('Insta360.AutoEdit.Desktop.exe','runtime/meishe/studio-exporter-service.exe',
 'runtime/meishe-sdk/NvEffectSdkCore.dll','runtime/meishe-sdk/meishesdk.lic',
 'runtime/mediasdk/bin/MediaSDK.dll','runtime/mediasdk/bin/Insta360SdkPreviewStream.exe',
 'sdk-worker/Insta360SdkWorker.exe','sdk-worker/Insta360SdkBridge.dll','libvlc/win-x64/libvlc.dll')
foreach($relative in $required){if(-not(Test-Path -LiteralPath (Join-Path $stage $relative))){throw "Missing required runtime: $relative"}}
& (Join-Path $PSScriptRoot 'verify-models.ps1') -ModelDirectory (Join-Path $stage 'models')
foreach ($relative in @('runtime/meishe-sdk/NvEffectSdkCore.dll','runtime/meishe-sdk/meishesdk.lic','runtime/meishe-sdk/msvcp140.dll','runtime/meishe-sdk/vcruntime140.dll','runtime/meishe-sdk/vcruntime140_1.dll','assets/auto_frame/wavebeat_5292e734.FP16.ins','assets/auto_frame/Rocker Trap.mp3')) {
    $file = Join-Path $stage $relative
    if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0) { throw "Missing or empty release asset: $relative" }
}
# All vendor runtime DLLs and models are preserved. No CUDA/OpenCL/D3D/backend pruning.
$sdkRemoved=@($removed | Where-Object {$_.path -match '^runtime/mediasdk/' -and $_.path -match '\.(dll|ins|mnn|bin|param)$'})
if($sdkRemoved.Count){throw 'A vendor GPU/model runtime was unexpectedly excluded.'}
$archives=[Collections.Generic.List[object]]::new()
@{source=$source;stage=$stage;files=$kept;excluded=$removed;gpuPolicy='All MediaSDK DLLs/models retained; Intel/AMD/NVIDIA code paths unchanged'} |
 ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $output 'payload-manifest.json') -Encoding utf8
Push-Location $output
try{
    if($Format -in @('Both','7z')){
        $archive=Join-Path $output 'Insta360.AutoEdit.Desktop-win-x64.7z'
        & $SevenZipPath a -t7z -mx=7 -m0=LZMA2 -md=64m -ms=on -mmt=2 -bsp0 -bb0 $archive './Insta360.AutoEdit.Desktop/*' *> (Join-Path $output '7z-create.log')
        if($LASTEXITCODE -ne 0){throw '7z creation failed; see 7z-create.log'}
        & $SevenZipPath t -bsp0 $archive *> (Join-Path $output '7z-test.log')
        if($LASTEXITCODE -ne 0){throw '7z verification failed; see 7z-test.log'}
        $archives.Add(@{path=$archive;bytes=(Get-Item -LiteralPath $archive).Length;sha256=(Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash})
        Write-Output "Verified 7z: $((Get-Item -LiteralPath $archive).Length) bytes"
    }
    if($Format -in @('Both','Zip')){
        $archive=Join-Path $output 'Insta360.AutoEdit.Desktop-win-x64.zip'
        [IO.Compression.ZipFile]::CreateFromDirectory($stage,$archive,[IO.Compression.CompressionLevel]::SmallestSize,$false)
        if($SevenZipPath){
            & $SevenZipPath t -bsp0 $archive *> (Join-Path $output 'zip-test.log')
            if($LASTEXITCODE -ne 0){throw 'ZIP verification failed; see zip-test.log'}
        }
        $archives.Add(@{path=$archive;bytes=(Get-Item -LiteralPath $archive).Length;sha256=(Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash})
        Write-Output "Verified ZIP: $((Get-Item -LiteralPath $archive).Length) bytes"
    }
}finally{Pop-Location}
@{status='PASS';source=$source;files=$kept.Count;payloadBytes=($kept|Measure-Object bytes -Sum).Sum;
 removedBytes=($removed|Measure-Object bytes -Sum).Sum;removedFiles=$removed.Count;archives=$archives} |
 ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $output 'package-report.json') -Encoding utf8
Write-Output "PASS release package: $output"
