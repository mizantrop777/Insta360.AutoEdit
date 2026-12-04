param([Parameter(Mandatory=$true)][string]$ModelDirectory)
$ErrorActionPreference = 'Stop'
$required = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'required-models.txt') | Where-Object { $_.Trim() })
$missing = @($required | Where-Object {
    $file = Join-Path $ModelDirectory $_
    !(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0
})
if ($missing.Count) {
    throw ("Missing or empty AutoEdit models in {0}: {1}" -f $ModelDirectory, ($missing -join ', '))
}
Write-Output ("PASS AutoEdit models: {0} required files in {1}" -f $required.Count, $ModelDirectory)
