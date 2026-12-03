param([string]$SdkBin,[string]$LibExe,[string]$DumpbinExe,[string]$OutputDirectory)
$ErrorActionPreference='Stop'
foreach ($module in @('opencv_core470','opencv_imgproc470')) {
    $dll=Join-Path $SdkBin ($module+'.dll')
    $symbols=@(& $DumpbinExe /nologo /exports $dll | ForEach-Object { if ($_ -match '^\s+\d+\s+[0-9A-F]+\s+[0-9A-F]+\s+(\S+)') { $Matches[1] } })
    if ($LASTEXITCODE -ne 0 -or $symbols.Count -lt 100) { throw "Cannot inspect SDK exports: $module" }
    $def=Join-Path $OutputDirectory ($module+'.def')
    @("LIBRARY $module.dll",'EXPORTS')+$symbols | Set-Content -LiteralPath $def -Encoding ascii
    & $LibExe /nologo /machine:x64 "/def:$def" "/out:$(Join-Path $OutputDirectory ($module+'.lib'))" | Out-Null
    if ($LASTEXITCODE) { throw "Cannot generate SDK import library: $module" }
}
