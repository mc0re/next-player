<#
.SYNOPSIS
    Check the binding redirects of a build output against the assemblies in it.

.DESCRIPTION
    check-redirects.ps1 [-Configuration Debug|Release] [-Folder <bin folder> -Config <file.config>] [-All]

    Without -Folder: checks the three outputs that run (NextPlayer.exe, PlayerTests.dll, VoiceControlLibraryTests.dll)
    of the given configuration. For every assembly reference whose version differs from the assembly file of the same
    name in the folder, it tells whether a bindingRedirect of the config covers it (old range contains the referenced
    version, newVersion is the version in the folder). A redirect whose newVersion is not the version in the folder is
    reported as well. Prints the problems (-All: also the covered references).

    Run it after a package upgrade and a build: a missing redirect fails only at run time, with a
    FileNotFoundException / FileLoadException for the old version. The test assemblies need their redirects in
    PlayerTests.dll.config etc., and MSTest 4 applies them only with Tests.runsettings (DisableAppDomain=false).

    Exit code 0 when every mismatch is covered, 1 otherwise.
#>
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [string]$Folder,
    [string]$Config,
    [switch]$All
)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent

function Test-Output([string]$folder, [string]$config) {
    $files = @{}
    $images = Get-ChildItem $folder -File | Where-Object { $_.Extension -in '.dll', '.exe' }
    foreach ($f in $images) {
        try { $files[[Reflection.AssemblyName]::GetAssemblyName($f.FullName).Name] = [Reflection.AssemblyName]::GetAssemblyName($f.FullName).Version }
        catch [BadImageFormatException] { }   # native DLL
    }

    $redirects = @{}
    $ns = @{ a = 'urn:schemas-microsoft-com:asm.v1' }
    foreach ($d in (Select-Xml -Path $config -XPath '//a:dependentAssembly' -Namespace $ns)) {
        $id = $d.Node.assemblyIdentity; $br = $d.Node.bindingRedirect
        if ($id -and $br) { $redirects[$id.name] = [pscustomobject]@{ Old = $br.oldVersion; New = $br.newVersion } }
    }

    $bad = 0
    $lines = [System.Collections.Generic.List[string]]::new()
    foreach ($f in $images) {
        $stream = [IO.File]::OpenRead($f.FullName)
        try {
            $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
            if (-not $pe.HasMetadata) { continue }
            $md = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
            foreach ($h in $md.AssemblyReferences) {
                $ref = $md.GetAssemblyReference($h)
                $name = $md.GetString($ref.Name)
                if (-not $files.ContainsKey($name) -or $ref.Version -eq $files[$name]) { continue }

                $red = $redirects[$name]
                $ok = $false
                if ($red) {
                    $lo, $hi = $red.Old -split '-'
                    if (-not $hi) { $hi = $lo }
                    $ok = [version]$lo -le $ref.Version -and $ref.Version -le [version]$hi -and [version]$red.New -eq $files[$name]
                }
                if (-not $ok) { $bad++ }
                if (-not $ok -or $All) {
                    $lines.Add(('{0,-8} {1} references {2} {3}, the folder has {4}; redirect: {5}' -f $(if ($ok) { 'ok' } else { 'MISSING' }),
                        $f.Name, $name, $ref.Version, $files[$name], $(if ($red) { "$($red.Old) -> $($red.New)" } else { 'none' })))
                }
            }
        }
        finally { $stream.Dispose() }
    }
    foreach ($k in $redirects.Keys) {
        if ($files.ContainsKey($k) -and [version]$redirects[$k].New -ne $files[$k]) {
            $bad++
            $lines.Add("WRONG    redirect of $k to $($redirects[$k].New), the folder has $($files[$k])")
        }
    }
    return [pscustomobject]@{ Bad = $bad; Lines = $lines }
}

$targets = [System.Collections.Generic.List[object]]::new()
if ($Folder) {
    if (-not $Config) { throw '-Folder needs -Config' }
    $targets.Add(@($Folder, $Config))
}
else {
    foreach ($o in @(@('NextPlayer', 'NextPlayer.exe.config'), @('PlayerTests', 'PlayerTests.dll.config'),
                     @('VoiceControlLibraryTests', 'VoiceControlLibraryTests.dll.config'))) {
        $bin = Join-Path $Repo "$($o[0])\bin\$Configuration"
        $targets.Add(@($bin, (Join-Path $bin $o[1])))
    }
}

$total = 0
foreach ($t in $targets) {
    if (-not (Test-Path $t[1])) { throw "Config not found: $($t[1]) (build first)" }
    "== $($t[1])"
    $r = Test-Output $t[0] $t[1]
    $r.Lines
    if ($r.Bad -eq 0) { 'no problems' }
    $total += $r.Bad
}
if ($total -gt 0) { "$total problem(s)"; exit 1 }
