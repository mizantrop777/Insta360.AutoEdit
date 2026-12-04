# Resolve external inputs only. Never use this path for our own bridge sources or outputs.
function Resolve-AutoEditDependenciesRoot {
    param([string]$Repository, [string]$DependenciesRoot)
    if (!$DependenciesRoot) { $DependenciesRoot = $env:AutoEditDependenciesRoot }
    if (!$DependenciesRoot) {
        $marker = 'vcpkg_installed/x64-windows-static/include/libavformat/avformat.h'
        $parent = Split-Path $Repository -Parent
        if (Test-Path -LiteralPath (Join-Path $Repository $marker) -PathType Leaf) {
            $DependenciesRoot = $Repository
        } elseif (Test-Path -LiteralPath (Join-Path $parent $marker) -PathType Leaf) {
            $DependenciesRoot = $parent
        } else {
            $DependenciesRoot = $Repository
        }
    }
    return [IO.Path]::GetFullPath($DependenciesRoot)
}
