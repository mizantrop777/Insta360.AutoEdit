param([ValidateSet('Mnn','Media')][string]$Bridge = 'Mnn')
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$native = Join-Path $repository "native/Insta360.AutoEdit.$($Bridge)Bridge"
$build = Join-Path $native 'build-static-aot'
New-Item -ItemType Directory -Path $build -Force | Out-Null
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$installation = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$installation) { throw 'Visual Studio C++ tools not found.' }
$vcvars = Join-Path $installation 'VC/Auxiliary/Build/vcvars64.bat'
$script = Join-Path $build 'build.cmd'
if ($Bridge -eq 'Mnn') {
    $mnnBuild = Join-Path $repository 'tools/MNN/build-vs18-static'
    $options = '-DINSTA360_MNN_BRIDGE_STATIC=ON "-DMNN_BUILD_DIR={0}"' -f $mnnBuild
} else {
    $prefix = Join-Path $repository 'vcpkg_installed/x64-windows-static'
    $options = '-DINSTA360_MEDIA_BRIDGE_STATIC=ON "-DCMAKE_PREFIX_PATH={0}"' -f $prefix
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
