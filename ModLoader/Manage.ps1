param(
    [ValidateSet('Install','Remove','Status','Build')][string]$Action = 'Status',
    [string]$BuildReferences
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$data = Join-Path $root 'School Days_Data'
$managed = Join-Path $data 'Managed'
$library = 'SchoolDaysMods.dll'
$dll = Join-Path $managed $library
$backup = Join-Path $PSScriptRoot 'Original'
$assemblies = Join-Path $data 'ScriptingAssemblies.json'
$startup = Join-Path $data 'RuntimeInitializeOnLoads.json'
$files = @($assemblies, $startup)
$encoding = [Text.UTF8Encoding]::new($false)

function Build-Library($name, $source, $references) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    $argsList = @('/nologo','/target:library','/nostdlib+','/noconfig','/optimize+', "/out:$name")
    foreach ($reference in $references) { $argsList += "/reference:$managed\$reference.dll" }
    & $compiler @argsList $source
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $source" }
}

if ($Action -eq 'Build') {
    if ($BuildReferences) { $managed = (Resolve-Path -LiteralPath $BuildReferences).Path }
    $refs = @('mscorlib','System','System.Core','netstandard','UnityEngine.CoreModule','Newtonsoft.Json')
    Build-Library "$PSScriptRoot\$library" "$PSScriptRoot\Loader.cs" $refs
    return
}
if (!(Test-Path -LiteralPath (Join-Path $root 'School Days.exe') -PathType Leaf) -or
    !(Test-Path -LiteralPath "$managed\Assembly-CSharp.dll" -PathType Leaf) -or
    !(Test-Path -LiteralPath $startup -PathType Leaf) -or !(Test-Path -LiteralPath $assemblies -PathType Leaf)) {
    throw 'Extract ModLoader and Mods beside School Days.exe in the Windows Unity Mono game folder.'
}
function Get-OriginalPath($path) { Join-Path $backup (Split-Path -Leaf $path) }
function Get-RegisteredText($path) {
    $raw = [IO.File]::ReadAllText((Get-OriginalPath $path))
    $doc = $raw | ConvertFrom-Json
    if ($path -eq $assemblies) {
        if (!$doc.names -or $doc.names.Count -ne $doc.types.Count -or $doc.names -contains $library) {
            throw "Unexpected assembly list. Check your game version."
        }
        $doc.names += $library
        $doc.types += 16
    } else {
        if (!$doc.root -or $doc.root.assemblyName -contains 'SchoolDaysMods') {
            throw "Unexpected startup list. Check your game version."
        }
        $doc.root += [PSCustomObject][ordered]@{
            assemblyName='SchoolDaysMods'; nameSpace='SchoolDaysMods'; className='Loader'
            methodName='Start'; loadTypes=1; isUnityClass=$false
        }
    }
    $doc | ConvertTo-Json -Depth 8 -Compress
}
if ($Action -eq 'Status') {
    $loaded = (Get-Content -LiteralPath $assemblies -Raw | ConvertFrom-Json).names -contains $library
    $hook = (Get-Content -LiteralPath $startup -Raw | ConvertFrom-Json).root.assemblyName -contains 'SchoolDaysMods'
    "DLL present = $(Test-Path -LiteralPath $dll), assembly registered = $loaded, startup registered = $hook"
    return
}
if (Get-Process -Name 'School Days' -ErrorAction SilentlyContinue) { throw 'Close School Days first.' }
if ($Action -eq 'Install') {
    $tested = 'AF3C3871721C88BCAB54B5DBBFED505D1F0F0BB16842B4420E693C75B68C3DA6'
    if ((Get-FileHash -LiteralPath "$managed\Assembly-CSharp.dll").Hash -ne $tested) {
        Write-Warning 'This build differs from the tested game. BetterBack may be incompatible.'
    }
    if (!(Test-Path -LiteralPath "$PSScriptRoot\$library")) { throw 'Run Build first.' }
    if (Test-Path -LiteralPath $dll) { throw 'Loader DLL already present. Check Status first.' }
    [IO.Directory]::CreateDirectory($backup) | Out-Null
    [IO.Directory]::CreateDirectory((Join-Path $root 'Mods')) | Out-Null
    foreach ($file in $files) {
        $original = Get-OriginalPath $file
        if (!(Test-Path -LiteralPath $original)) { Copy-Item -LiteralPath $file -Destination $original }
        if ((Get-FileHash -LiteralPath $file).Hash -ne (Get-FileHash -LiteralPath $original).Hash) {
            throw "$file differs from backup. Check for a game update before installing."
        }
    }
    $lists = @((Get-RegisteredText $assemblies), (Get-RegisteredText $startup))
    [IO.File]::Copy("$PSScriptRoot\$library", $dll, $false)
    try {
        for ($i=0; $i -lt $files.Count; $i++) {
            [IO.File]::WriteAllText($files[$i], $lists[$i], $encoding)
        }
    } catch {
        foreach ($file in $files) { Copy-Item -LiteralPath (Get-OriginalPath $file) -Destination $file -Force }
        Remove-Item -LiteralPath $dll
        throw
    }
    'Installed. Start School Days normally. Check ModLoader\Latest.log after launch.'
} else {
    if ((Test-Path -LiteralPath $dll) -and
        (Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath "$PSScriptRoot\$library").Hash) {
        throw 'The installed loader DLL has changed. Check the installed version before removal.'
    }
    foreach ($file in $files) {
        if ([IO.File]::ReadAllText($file) -cne (Get-RegisteredText $file)) {
            throw "$file changed since installation. Stopping to preserve your changes."
        }
    }
    foreach ($file in $files) { Copy-Item -LiteralPath (Get-OriginalPath $file) -Destination $file -Force }
    if (Test-Path -LiteralPath $dll) { Remove-Item -LiteralPath $dll }
    'Original startup lists restored. Mods and loader sources were kept.'
}
