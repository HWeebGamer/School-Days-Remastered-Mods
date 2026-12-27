param([string]$BuildReferences)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $PSScriptRoot).Parent.Parent.FullName
$managed = Join-Path $root 'School Days_Data\Managed'
if ($BuildReferences) { $managed = (Resolve-Path -LiteralPath $BuildReferences).Path }
$refs = @('mscorlib','System','System.Core','netstandard','UnityEngine.CoreModule','Assembly-CSharp','UnityEngine.UI')
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$options = @('/nologo','/target:library','/nostdlib+','/noconfig','/optimize+', "/out:$PSScriptRoot\BetterBack.dll",
    "/reference:$root\ModLoader\SchoolDaysMods.dll", "/reference:$PSScriptRoot\0Harmony.dll")
foreach ($ref in $refs) { $options += "/reference:$managed\$ref.dll" }
& $compiler @options "$PSScriptRoot\BetterBack.cs"
if ($LASTEXITCODE -ne 0) { throw 'BetterBack build failed.' }
