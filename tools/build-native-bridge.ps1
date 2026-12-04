param(
    [Parameter(Mandatory=$true)]
    [ValidateSet('Media','Mnn','Cv','Sdk')][string]$Bridge,
    [ValidateSet('Build','Rebuild','Clean')][string]$Action = 'Build',
    [string]$DependenciesRoot,
    [string]$SdkRoot
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'resolve-native-dependencies.ps1')
$dependencies = Resolve-AutoEditDependenciesRoot -Repository $repository -DependenciesRoot $DependenciesRoot
Write-Output "Native sources: $repository; external dependencies: $dependencies"
$native = Join-Path $repository "native/Insta360.AutoEdit.$($Bridge)Bridge"
$build = Join-Path $native 'build-managed'
if ($Action -eq 'Clean') {
    if (Test-Path -LiteralPath $build) {
        if ((Get-Item -LiteralPath $build).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Refusing to clean a reparse point: $build"
        }
        Remove-Item -LiteralPath $build -Recurse -Force
    }
    return
}
if ($Bridge -eq 'Sdk') {
    if ($Action -eq 'Rebuild') { & $PSCommandPath -Bridge Sdk -Action Clean }
    & (Join-Path $PSScriptRoot 'build-sdk-bridge.ps1') -BuildDirectory $build -PreviewStream -DependenciesRoot $dependencies -SdkRoot $SdkRoot
    foreach ($name in @('Insta360SdkBridge.dll','Insta360SdkWorker.exe','Insta360SdkPreviewStream.exe')) {
        if (!(Test-Path -LiteralPath (Join-Path $build $name) -PathType Leaf)) { throw "Missing SDK output: $name" }
    }
    return
}
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$installation = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$installation) { throw 'Visual Studio C++ x64 tools not found.' }
$vcvars = Join-Path $installation 'VC/Auxiliary/Build/vcvars64.bat'
New-Item -ItemType Directory -Path $build -Force | Out-Null
$options = ''
switch ($Bridge) {
    'Media' {
        $prefix = Join-Path $dependencies 'runtime/ffmpeg'
        if (!(Test-Path -LiteralPath (Join-Path $prefix 'include/libavformat/avformat.h'))) { throw "Missing FFmpeg headers: $prefix" }
        $options = '-DINSTA360_MEDIA_BRIDGE_STATIC=OFF -DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded "-DFFMPEG_INCLUDE_DIR={0}/include"' -f $prefix
        foreach ($lib in @('avformat','avcodec','avutil','swscale','swresample')) {
            $file = Join-Path $prefix "lib/$lib.lib"
            if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing FFmpeg library: $file" }
            $options += ' "-D{0}_LIBRARY={1}"' -f $lib.ToUpperInvariant(),$file
        }
    }
    'Mnn' {
        $mnn = Join-Path $dependencies 'runtime/mnn/lib/shared'
        $mnnDll = Join-Path $dependencies 'runtime/mnn/bin/MNN.dll'
        foreach ($file in @((Join-Path $mnn 'MNN.lib'), $mnnDll)) {
            if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing shared MNN dependency: $file" }
        }
        $options = '-DINSTA360_MNN_BRIDGE_STATIC=OFF "-DMNN_BUILD_DIR={0}" "-DMNN_ROOT={1}" "-DMNN_RUNTIME_DLL={2}"' -f $mnn,(Join-Path $dependencies 'runtime/mnn'),$mnnDll
    }
    'Cv' {
        $sdk = Resolve-AutoEditMediaSdkRoot -DependenciesRoot $dependencies -SdkRoot $SdkRoot
        $sdkBin = Join-Path $sdk 'bin'
        foreach ($name in @('opencv_core470.dll','opencv_imgproc470.dll')) {
            if (!(Test-Path -LiteralPath (Join-Path $sdkBin $name) -PathType Leaf)) { throw "Selected MediaSDK does not contain required OpenCV 4.7 library: $sdkBin/$name" }
        }
        $headers = Join-Path $dependencies 'runtime/opencv/include'
        if (!(Test-Path -LiteralPath $headers -PathType Container)) { throw "Missing OpenCV headers: $headers" }
        $options = '"-DINSTA360_OPENCV_BIN={0}" "-DINSTA360_OPENCV_HEADERS={1}"' -f $sdkBin,$headers
    }
}
$clean = if ($Action -eq 'Rebuild') { ' --clean-first' } else { '' }
$command = Join-Path $build 'build-managed.cmd'
$dll = Join-Path $build ("Insta360{0}Bridge.dll" -f $Bridge)
$exports = Join-Path $build 'exports.txt'
@('@echo off', ('call "{0}" >nul' -f $vcvars), 'if errorlevel 1 exit /b 1',
  ('cmake --fresh -S "{0}" -B "{1}" -G Ninja -DCMAKE_BUILD_TYPE=Release {2}' -f $native,$build,$options),
  'if errorlevel 1 exit /b 1', ('cmake --build "{0}" --config Release{1}' -f $build,$clean),
  'if errorlevel 1 exit /b 1',
  ('dumpbin /nologo /exports "{0}" > "{1}"' -f $dll,$exports),
  'if errorlevel 1 exit /b 1') | Set-Content -LiteralPath $command -Encoding ascii
& $command
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $dll -PathType Leaf)) { throw "Native $Bridge build failed." }
if ($Bridge -eq 'Media') {
    $header = Get-Content -LiteralPath (Join-Path $native 'Insta360MediaBridge.h') -Raw
    $symbols = [regex]::Matches($header, '\bINSTA360_MEDIA_API\s+[\w:\s*]+?\b(insta360_\w+)\s*\(')
    $exportText = Get-Content -LiteralPath $exports -Raw
    if ($symbols.Count -eq 0) { throw 'No MediaBridge exports found in the header.' }
    foreach ($symbol in $symbols) {
        $name = $symbol.Groups[1].Value
        if ($exportText -notmatch ('(?m)\s' + [regex]::Escape($name) + '\s*$')) { throw "Missing MediaBridge export: $name" }
    }
}
Write-Output "PASS native ${Bridge}: $dll"
