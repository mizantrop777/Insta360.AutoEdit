param([ValidateSet('Mnn','Media')][string]$Bridge = 'Mnn', [string]$DependenciesRoot)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'resolve-native-dependencies.ps1')
$dependencies = Resolve-AutoEditDependenciesRoot -Repository $repository -DependenciesRoot $DependenciesRoot
Write-Output "Native sources: $repository; external dependencies: $dependencies"
$native = Join-Path $repository "native/Insta360.AutoEdit.$($Bridge)Bridge"
$build = Join-Path $native 'build-static-aot'
New-Item -ItemType Directory -Path $build -Force | Out-Null
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$installation = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$installation) { throw 'Visual Studio C++ tools not found.' }
$vcvars = Join-Path $installation 'VC/Auxiliary/Build/vcvars64.bat'
$script = Join-Path $build 'build.cmd'
if ($Bridge -eq 'Mnn') {
    $mnnBuild = Join-Path $dependencies 'tools/MNN/build-vs18-static'
    $options = '-DINSTA360_MNN_BRIDGE_STATIC=ON "-DMNN_BUILD_DIR={0}" "-DMNN_ROOT={1}"' -f $mnnBuild,(Join-Path $dependencies 'tools/MNN')
} else {
    $prefix = Join-Path $dependencies 'tools/vcpkg_installed/x64-windows-static'
    if (!(Test-Path -LiteralPath (Join-Path $prefix 'include/libavformat/avformat.h'))) { throw "Missing FFmpeg headers: $prefix" }
    $options = '-DINSTA360_MEDIA_BRIDGE_STATIC=ON "-DFFMPEG_INCLUDE_DIR={0}/include"' -f $prefix
    foreach ($lib in @('avformat','avcodec','avutil','swscale','swresample')) {
        $file = Join-Path $prefix "lib/$lib.lib"
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing FFmpeg library: $file" }
        $options += ' "-D{0}_LIBRARY={1}"' -f $lib.ToUpperInvariant(),$file
    }
}
# A Visual Studio update may remove the exact compiler pinned in CMakeCache.txt.
# Refresh only this bridge's generated configuration when that compiler disappeared.
$refresh = '--fresh '
$cache = Join-Path $build 'CMakeCache.txt'
if (Test-Path -LiteralPath $cache) {
    $compilerEntries = Select-String -LiteralPath $cache -Pattern '^CMAKE_(C|CXX)_COMPILER:FILEPATH=(.+)$'
    foreach ($entry in $compilerEntries) {
        if (!(Test-Path -LiteralPath $entry.Matches[0].Groups[2].Value -PathType Leaf)) {
            $refresh = '--fresh '
            break
        }
    }
}
@('@echo off', ('call "{0}" >nul' -f $vcvars), 'if errorlevel 1 exit /b 1',
 ('cmake {3}-S "{0}" -B "{1}" -G Ninja -DCMAKE_BUILD_TYPE=Release {2}' -f $native,$build,$options,$refresh),
 'if errorlevel 1 exit /b 1', ('cmake --build "{0}" --config Release' -f $build)) | Set-Content -LiteralPath $script -Encoding ascii
& $script
if ($LASTEXITCODE -ne 0) { throw "Static $Bridge bridge build failed." }
