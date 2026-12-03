[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$PublishDirectory,
    [Parameter(Mandatory=$true)][string]$ProjectDirectory
)
$ErrorActionPreference='Stop'
$project=[IO.Path]::GetFullPath($ProjectDirectory).TrimEnd('\','/')
$allowed=Join-Path $project 'bin'
$target=[IO.Path]::GetFullPath($PublishDirectory).TrimEnd('\','/')
if(-not $target.StartsWith($allowed+'\',[StringComparison]::OrdinalIgnoreCase)){
    throw 'Publication cleanup is only allowed inside this project bin directory.'
}
if(-not(Test-Path -LiteralPath $target -PathType Container)){return}
# Refuse linked output roots/ancestors: never follow a redirected bin/publish path.
$current=Get-Item -LiteralPath $target -Force
while($current -and $current.FullName.Length -gt $project.Length){
    if(($current.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw "Linked publication ancestor is not allowed: $($current.FullName)"}
    $current=$current.Parent
}
$exe=Join-Path $target 'Insta360.AutoEdit.Desktop.exe'
if(Test-Path -LiteralPath $exe -PathType Leaf){
    try{$lease=[IO.File]::Open($exe,[IO.FileMode]::Open,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None);$lease.Dispose()}
    catch{throw 'Close Insta360 AutoEdit before publishing. No publication files have been removed.'}
}
$script:removedFiles=0
$script:preserved=0
function Clear-PublicationItem($item){
    $full=[IO.Path]::GetFullPath($item.FullName)
    if(-not $full.StartsWith($target+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Cleanup item escaped the verified publication directory.'}
    if($full -eq (Join-Path $target 'data') -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){
        $script:preserved++;return
    }
    if($item.PSIsContainer){
        foreach($child in Get-ChildItem -LiteralPath $full -Force){Clear-PublicationItem $child}
        # A retained junction keeps its ancestors alive. Never recursively delete them.
        if(-not(Get-ChildItem -LiteralPath $full -Force | Select-Object -First 1)){
            Remove-Item -LiteralPath $full -Force
        }
    }else{
        Remove-Item -LiteralPath $full -Force
        $script:removedFiles++
    }
}
foreach($item in Get-ChildItem -LiteralPath $target -Force){Clear-PublicationItem $item}
Write-Output "Publication cleaned: $script:removedFiles generated files removed; $script:preserved data/link entries preserved."
