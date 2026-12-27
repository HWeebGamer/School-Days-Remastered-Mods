param(
    [Parameter(Mandatory)][string]$GameRoot,
    [Parameter(Mandatory)][string]$HarmonyPath
)
$ErrorActionPreference = 'Stop'
$managed = (Resolve-Path -LiteralPath (Join-Path $GameRoot 'School Days_Data\Managed')).Path
$harmony = (Resolve-Path -LiteralPath $HarmonyPath).Path
$hash = 'E96FC01100B6BBDC094B900EFE47850CF97AA9DF7C6A78CBE723B1DECF5A506A'
if ((Get-FileHash -LiteralPath $harmony).Hash -ne $hash) {
    throw 'Expected 0Harmony.dll from Lib.Harmony 2.3.3, lib/net472.'
}
$localHarmony = Join-Path $PSScriptRoot 'Mods\BetterBack\0Harmony.dll'
if ($localHarmony -ne $harmony) { Copy-Item -LiteralPath $harmony -Destination $localHarmony }
& "$PSScriptRoot\ModLoader\Manage.ps1" Build -BuildReferences $managed
& "$PSScriptRoot\Mods\BetterBack\Build.ps1" -BuildReferences $managed

# Only ship these files. Neither the game directory nor local backups are archived.
$files = @(
    'ModLoader/Install.cmd', 'ModLoader/Uninstall.cmd', 'ModLoader/Manage.ps1',
    'ModLoader/README.txt', 'ModLoader/SchoolDaysMods.dll',
    'Mods/README.txt', 'Mods/BetterBack/mod.json', 'Mods/BetterBack/BetterBack.dll',
    'Mods/BetterBack/0Harmony.dll', 'Mods/BetterBack/LICENSE'
)
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out = Join-Path $PSScriptRoot 'dist'
[IO.Directory]::CreateDirectory($out) | Out-Null
$name = 'School-Days-Remastered-Mods-v1.0.0.zip'
$zipPath = Join-Path $out $name
if (Test-Path -LiteralPath $zipPath) { throw 'Move the existing release ZIP out of dist before rebuilding.' }
$zip = [IO.Compression.ZipFile]::Open($zipPath, 'Create')
try {
    foreach ($file in $files) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $PSScriptRoot $file), $file) | Out-Null
    }
} finally { $zip.Dispose() }
$digest = (Get-FileHash -LiteralPath $zipPath).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$zipPath.sha256", "$digest  $name`n", [Text.Encoding]::ASCII)
"Created $zipPath"
"SHA256 $digest"
