#Requires -Version 7.0
# Build the two core/Fika pairs without installing them in either game.
[CmdletBinding()]
param(
    [string]$Spt41Root,
    [string]$Spt50Root
)

$ErrorActionPreference = 'Stop'

function Get-UseItemsWorktree([string]$branch) {
    foreach ($line in (git -C $PSScriptRoot worktree list --porcelain)) {
        if ($line.StartsWith('worktree ')) { $path = $line.Substring(9) }
        if ($line -eq "branch refs/heads/$branch") { return $path }
    }
    throw "Check out $branch in a worktree or specify its repository root."
}

function Assert-UseItemsPackage([string]$path, [string]$plugin, [string]$version, [hashtable]$target) {
    $zip = [IO.Compression.ZipFile]::OpenRead($path)
    $stream = [IO.MemoryStream]::new()
    try {
        $files = @("$plugin.dll", 'LICENSE')
        if ($plugin -eq 'UseItemsAnywhere') { $files += 'quickusewheel', 'itemusedelaytimer' }
        $folder = 'BepInEx/plugins/UseItemsAnywhere'
        if ($zip.Entries.Count -ne $files.Count) { throw "Unexpected file count in $path" }
        foreach ($file in $files) {
            if (!$zip.GetEntry("$folder/$file").Length) { throw "Missing or empty $file in $path" }
        }

        $entry = $zip.GetEntry("$folder/$plugin.dll").Open()
        try { $entry.CopyTo($stream) } finally { $entry.Dispose() }
        $stream.Position = 0
        $module = [Mono.Cecil.ModuleDefinition]::ReadModule($stream)
        try {
            if ($plugin -eq 'UseItemsAnywhere') {
                if ($target.Spt -eq '5.0.x') {
                    $dependency = $module.GetType('UseItemsAnywhere.Plugin').CustomAttributes | Where-Object {
                        $_.AttributeType.Name -eq 'BepInDependency' -and
                        $_.Constructor.Parameters[1].ParameterType.FullName -eq 'System.String' -and
                        $_.ConstructorArguments[0].Value -eq 'com.sptushonka.core'
                    }
                    if (!$dependency -or $dependency.ConstructorArguments[1].Value -ne '~5.0.0') {
                        throw "Expected the SPT core dependency to cover 5.0.x in $path"
                    }
                }
                $fields = $module.GetType('UseItemsAnywhere.Plugin').Fields
                if (($fields | Where-Object Name -eq 'PluginVersion').Constant -ne $version -or
                    ($fields | Where-Object Name -eq 'TarkovVersion').Constant -ne $target.EftBuild -or
                    $module.Assembly.Name.Version.ToString(3) -ne $version) {
                    throw "Wrong core version or EFT build in $path"
                }
            } else {
                # PluginVersion is a C# constant embedded in the add-on at compile time.
                $sync = $module.GetType('UseItemsAnywhereFika.FikaSyncPlugin')
                $codec = $module.GetType('UseItemsAnywhereFika.RulesCodec')
                $core = $module.AssemblyReferences | Where-Object Name -eq 'UseItemsAnywhere'
                $fika = $module.AssemblyReferences | Where-Object Name -eq 'Fika.Core'
                if ($fika.Version.Major -ne $target.FikaMajor) { throw "Wrong Fika Core generation in $path" }
                if ($core.Version.ToString(3) -ne $version) { throw "Wrong core reference in $path" }
                foreach ($method in 'Update', 'ReceiveRequest', 'DecodeReply') {
                    $owner = if ($method -eq 'DecodeReply') { $codec } else { $sync }
                    $body = ($owner.Methods | Where-Object Name -eq $method).Body
                    if ($body.Instructions.Operand -notcontains $version) {
                        throw "Missing core version $version in $plugin.$method"
                    }
                }
            }
        } finally { $module.Dispose() }
    } finally {
        $stream.Dispose()
        $zip.Dispose()
    }
}

if (!$Spt41Root) { $Spt41Root = Get-UseItemsWorktree '4.1.x-dev' }
if (!$Spt50Root) { $Spt50Root = Get-UseItemsWorktree '5.0.x-dev' }
$targets = @(
    @{ Spt = '4.1.x'; Root = $Spt41Root; EftBuild = 40743; FikaMajor = 2 }
    @{ Spt = '5.0.x'; Root = $Spt50Root; EftBuild = 48982; FikaMajor = 3 }
)
Add-Type -LiteralPath (Join-Path $Spt41Root '../../BepInEx/core/Mono.Cecil.dll')
$version = $null
$packages = @()
foreach ($target in $targets) {
    $spt = $target.Spt
    $root = (Resolve-Path -LiteralPath $target.Root).Path
    $props = [xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)
    $current = $props.SelectSingleNode('/Project/PropertyGroup/UseItemsCoreVersion').InnerText
    if (!$current -or ($version -and $version -ne $current)) { throw 'Both branches must use the same core version.' }
    $version = $current

    $project = Join-Path $root 'UseItemsAnywhereFika/UseItemsAnywhereFika.csproj'
    dotnet build $project -c Release -t:Rebuild -p:DeployOnBuild=false -p:PackageUseItemsAnywhere=true
    if ($LASTEXITCODE) { throw "SPT $spt build failed" }
    foreach ($plugin in 'UseItemsAnywhere', 'UseItemsAnywhereFika') {
        $path = Join-Path $root "artifacts/packages/Release/$plugin-$version-SPT-$spt.zip"
        Assert-UseItemsPackage $path $plugin $version $target
        $packages += $path
    }
}

# Stage only after both builds and all four checks succeed.
$destination = New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot "artifacts/releases/$version") -Force
foreach ($file in (Copy-Item -LiteralPath $packages -Destination $destination.FullName -PassThru)) {
    Write-Host "$((Get-FileHash -LiteralPath $file.FullName).Hash)  $($file.Name)"
}
Write-Host "Attach all four ZIPs from $($destination.FullName) to release V$version."
