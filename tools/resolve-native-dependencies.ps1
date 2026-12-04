# Source and output paths always remain in the repository.
# External inputs default to the same checkout, with explicit overrides only.
function Resolve-AutoEditDependenciesRoot {
    param([string]$Repository, [string]$DependenciesRoot)
    if (!$DependenciesRoot) { $DependenciesRoot = $env:AutoEditDependenciesRoot }
    if (!$DependenciesRoot) { $DependenciesRoot = $Repository }
    return [IO.Path]::GetFullPath($DependenciesRoot)
}
function Resolve-AutoEditMediaSdkRoot {
    param([string]$DependenciesRoot, [string]$SdkRoot)
    if (!$SdkRoot) { $SdkRoot = Join-Path $DependenciesRoot 'runtime/mediasdk' }
    $SdkRoot = [IO.Path]::GetFullPath($SdkRoot)
    foreach ($file in @('include/stitcher/ins_stitcher.h','lib/MediaSDK.lib','bin/MediaSDK.dll')) {
        if (!(Test-Path -LiteralPath (Join-Path $SdkRoot $file) -PathType Leaf)) { throw "Missing MediaSDK file: $SdkRoot/$file" }
    }
    return $SdkRoot
}
