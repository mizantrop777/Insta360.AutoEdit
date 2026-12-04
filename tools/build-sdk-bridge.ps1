param(
    [string]$SdkRoot,
    [string]$DependenciesRoot,
    [string]$BuildDirectory,
    [switch]$RealtimeProbe,
    [switch]$PreviewStream,
    [switch]$MetadataProbe,
    [switch]$FileInputProbe,
    [switch]$ContractProbe,
    [switch]$GyroProbe
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'resolve-native-dependencies.ps1')
$dependencies = Resolve-AutoEditDependenciesRoot -Repository $repository -DependenciesRoot $DependenciesRoot
Write-Output "Native sources: $repository; external dependencies: $dependencies"
if (!$SdkRoot) {
    $packages = Join-Path $dependencies 'sdk/Windows_CameraSDK-2.1.8_MediaSDK-3.1.5'
    $SdkRoot = (Get-ChildItem -LiteralPath $packages -Directory -Filter 'MediaSDK-*' | Sort-Object Name | Select-Object -Last 1).FullName
}
if (!$SdkRoot -or !(Test-Path -LiteralPath (Join-Path $SdkRoot 'lib/MediaSDK.lib'))) { throw 'Official Windows MediaSDK package not found.' }
if (!$BuildDirectory) { $BuildDirectory = Join-Path $repository 'native/Insta360.AutoEdit.SdkBridge/build-managed' }
$BuildDirectory = [IO.Path]::GetFullPath($BuildDirectory)
New-Item -ItemType Directory -Path $BuildDirectory -Force | Out-Null
$developerEnvironmentBackup = @{}
if (!(Get-Command cl.exe -ErrorAction SilentlyContinue)) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $installation = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if (!$installation) { throw 'Visual Studio C++ x64 tools not found.' }
    $vcvars = Join-Path $installation 'VC/Auxiliary/Build/vcvars64.bat'
    # Import the developer environment without printing its contents.
    $environmentScript = Join-Path $BuildDirectory 'sdk-environment.cmd'
    @('@echo off', ('call "{0}" >nul' -f $vcvars), 'if errorlevel 1 exit /b 1', 'set') | Set-Content -LiteralPath $environmentScript -Encoding ascii
    $developerEnvironment = & $environmentScript
    if ($LASTEXITCODE -ne 0) { throw 'vcvars64 failed.' }
    foreach ($line in $developerEnvironment) {
        if ($line -match '^([^=]+)=(.*)$') {
            $developerEnvironmentBackup[$matches[1]] = [Environment]::GetEnvironmentVariable($matches[1], 'Process')
            [Environment]::SetEnvironmentVariable($matches[1], $matches[2], 'Process')
        }
    }
}
$native = Join-Path $repository 'native/Insta360.AutoEdit.SdkBridge'
Push-Location $BuildDirectory
try {
    & cl.exe /nologo /EHsc /std:c++20 /O2 /MD /LD "/I$(Join-Path $SdkRoot 'include')" (Join-Path $native 'SdkBridge.cpp') /link (Join-Path $SdkRoot 'lib/MediaSDK.lib') opengl32.lib /OUT:Insta360SdkBridge.dll /IMPLIB:Insta360SdkBridge.lib
    if ($LASTEXITCODE -ne 0) { throw 'SDK bridge build failed.' }
    & cl.exe /nologo /EHsc /std:c++20 /O2 /MD /DNOMINMAX /DWIN32_LEAN_AND_MEAN (Join-Path $native 'SdkWorker.cpp') /link Insta360SdkBridge.lib windowscodecs.lib ole32.lib /OUT:Insta360SdkWorker.exe
    if ($LASTEXITCODE -ne 0) { throw 'SDK worker build failed.' }
    if ($GyroProbe) {
    $gyroMetadataRoot = Join-Path (Split-Path $SdkRoot -Parent) 'InsMetaDataSDK-20260629_184853-2.0.2-win64-default'
    & cl.exe /nologo /EHsc /std:c++20 /O2 /MD /DNOMINMAX "/I$(Join-Path $gyroMetadataRoot 'include')" (Join-Path $native 'SdkGyroWorker.cpp') /link (Join-Path $gyroMetadataRoot 'lib/InsMetaDataSDK.lib') /OUT:Insta360SdkGyroWorker.exe
    if ($LASTEXITCODE -ne 0) { throw 'SDK gyro worker build failed.' }
    }
    if ($ContractProbe) {
        & cl.exe /nologo /EHsc /std:c++20 /O2 /MD /DNOMINMAX /DWIN32_LEAN_AND_MEAN (Join-Path $native 'SdkContractProbe.cpp') /link Insta360SdkBridge.lib /OUT:Insta360SdkContractProbe.exe
        if ($LASTEXITCODE -ne 0) { throw 'SDK mobile contract probe build failed.' }
    }
    if ($FileInputProbe) {
        & cl.exe /nologo /EHsc /std:c++20 /O2 /MD /DNOMINMAX /DWIN32_LEAN_AND_MEAN "/I$(Join-Path $SdkRoot 'include')" (Join-Path $native 'SdkFileInputProbe.cpp') /link (Join-Path $SdkRoot 'lib/MediaSDK.lib') /OUT:Insta360SdkFileInputProbe.exe
        if ($LASTEXITCODE -ne 0) { throw 'Research offline file input probe build failed.' }
    }
    if ($RealtimeProbe -or $PreviewStream) {
        $ffmpeg = Join-Path $dependencies 'vcpkg_installed/x64-windows-static'
        $ffmpegLibraries = @('avformat','avcodec','avutil','swscale','swresample') | ForEach-Object { Join-Path $ffmpeg "lib/$_.lib" }
        $realtimeSource = if ($PreviewStream) { 'SdkPreviewStream.cpp' } else { 'SdkRealtimeProbe.cpp' }
        $realtimeOutput = if ($PreviewStream) { 'Insta360SdkPreviewStream.exe' } else { 'Insta360SdkRealtimeProbe.exe' }
        & cl.exe /nologo /EHsc /std:c++20 /O2 /MT /DNOMINMAX /DWIN32_LEAN_AND_MEAN "/I$(Join-Path $SdkRoot 'include')" "/I$(Join-Path $ffmpeg 'include')" (Join-Path $native $realtimeSource) /link (Join-Path $SdkRoot 'lib/MediaSDK.lib') @ffmpegLibraries secur32.lib ncrypt.lib crypt32.lib ws2_32.lib mfuuid.lib strmiids.lib ole32.lib user32.lib bcrypt.lib "/OUT:$realtimeOutput"
        if ($LASTEXITCODE -ne 0) { throw 'Research realtime probe build failed.' }
    }
    if ($MetadataProbe) {
        $metadataRoot = Join-Path (Split-Path $SdkRoot -Parent) 'InsMetaDataSDK-20260629_184853-2.0.2-win64-default'
        & cl.exe /nologo /EHsc /std:c++20 /O2 /MD /DNOMINMAX "/I$(Join-Path $metadataRoot 'include')" (Join-Path $native 'SdkMetadataProbe.cpp') /link (Join-Path $metadataRoot 'lib/InsMetaDataSDK.lib') /OUT:Insta360SdkMetadataProbe.exe
        if ($LASTEXITCODE -ne 0) { throw 'Research metadata probe build failed.' }
    }
} finally {
    Pop-Location
    foreach ($name in $developerEnvironmentBackup.Keys) { [Environment]::SetEnvironmentVariable($name, $developerEnvironmentBackup[$name], 'Process') }
}
Write-Output "SDK bridge and worker: $BuildDirectory"
