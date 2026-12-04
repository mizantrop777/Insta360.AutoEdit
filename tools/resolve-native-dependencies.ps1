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
    if (!$SdkRoot) { $SdkRoot = $env:AutoEditSdkRoot }
    if (!$SdkRoot) {
        $tools = Join-Path $DependenciesRoot 'tools'
        $packages = @(Get-ChildItem -LiteralPath $tools -Directory -Filter 'Windows_CameraSDK-*')
        $candidates = @(
            Get-ChildItem -LiteralPath $tools -Directory -Filter 'MediaSDK-*'
            foreach ($package in $packages) {
                $package
                Get-ChildItem -LiteralPath $package.FullName -Directory -Filter 'MediaSDK-*'
            }
        ) | Where-Object {
            (Test-Path -LiteralPath (Join-Path $_.FullName 'include/stitcher/ins_stitcher.h') -PathType Leaf) -and
            (Test-Path -LiteralPath (Join-Path $_.FullName 'lib/MediaSDK.lib') -PathType Leaf) -and
            (Test-Path -LiteralPath (Join-Path $_.FullName 'bin/MediaSDK.dll') -PathType Leaf)
        }
        $candidates = @($candidates)
        if ($candidates.Count -ne 1) {
            throw "Expected exactly one MediaSDK package in $tools; found $($candidates.Count). Set AutoEditSdkRoot or -SdkRoot to its directory containing include/lib/bin."
        }
        $SdkRoot = $candidates[0].FullName
    }
    $SdkRoot = [IO.Path]::GetFullPath($SdkRoot)
    foreach ($file in @('include/stitcher/ins_stitcher.h','lib/MediaSDK.lib','bin/MediaSDK.dll')) {
        if (!(Test-Path -LiteralPath (Join-Path $SdkRoot $file) -PathType Leaf)) { throw "Missing MediaSDK file: $SdkRoot/$file" }
    }
    return $SdkRoot
}
