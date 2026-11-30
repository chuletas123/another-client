param([int]$ParentId,[long]$ParentStarted,[string]$CleanupRoot)
$ErrorActionPreference='Stop'
$target=[IO.Path]::GetFullPath($CleanupRoot).TrimEnd('\')
$temp=[IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')+'\'
if(-not $target.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase)){exit 1}
if([IO.Path]::GetDirectoryName($target) -ne $temp.TrimEnd('\')){exit 1}
if([IO.Path]::GetFileName($target) -notmatch '^AnotherClient-Uninstall-[a-f0-9]{32}$'){exit 1}
if(-not [string]::Equals([IO.Path]::GetFullPath($PSCommandPath),[IO.Path]::Combine($target,'Cleanup.ps1'),[StringComparison]::OrdinalIgnoreCase)){exit 1}
for($at=$target;$at;$at=[IO.Path]::GetDirectoryName($at)){
    if(([IO.File]::GetAttributes($at) -band [IO.FileAttributes]::ReparsePoint) -ne 0){exit 1}
    if([IO.Path]::GetPathRoot($at) -eq $at){break}
}
try {
    $parent=[Diagnostics.Process]::GetProcessById($ParentId)
    if($parent.StartTime.ToUniversalTime().Ticks -ne $ParentStarted){exit 1}
    if(-not $parent.WaitForExit(30000)){exit 1}
} catch [ArgumentException] {}
foreach($name in @('Uninstall.exe','Cleanup.ps1')){
    $file=[IO.Path]::Combine($target,$name)
    if([IO.File]::Exists($file)){
        if(([IO.File]::GetAttributes($file) -band [IO.FileAttributes]::ReparsePoint) -ne 0){exit 1}
        [IO.File]::Delete($file)
    }
}
if([IO.Directory]::GetFileSystemEntries($target).Length -eq 0){[IO.Directory]::Delete($target,$false)}
