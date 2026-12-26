param([string]$GameDir, [switch]$BuildOnly)
$ErrorActionPreference = 'Stop'
try {
    if (-not $GameDir) { $GameDir = Read-Host 'Paste the Software Inc game folder (Steam > Manage > Browse local files)' }
    $GameDir = $GameDir.Trim().Trim('"')
    $managed = Join-Path $GameDir 'Software Inc_Data\Managed'
    $source = Join-Path $PSScriptRoot 'FrameworkExpansionNative.cs'
    $required = @('mscorlib.dll','System.dll','System.Core.dll','Assembly-CSharp.dll','Assembly-CSharp-firstpass.dll','UnityEngine.CoreModule.dll','UnityEngine.UI.dll','UnityEngine.UIModule.dll')
    foreach ($name in $required) {
        if (-not (Test-Path -LiteralPath (Join-Path $managed $name))) { throw "Missing game reference: $name in $managed" }
    }
    $hash = (Get-FileHash -LiteralPath (Join-Path $managed 'Assembly-CSharp.dll') -Algorithm SHA256).Hash
    if ($hash -ne '9a0dd0666596a9e4f9fc0ce073568b85e1a1b10bbc3d1fa740e36631a9b40faa') {
        throw "This development build targets the inspected BetaSteam 2.0.8 only. Assembly hash: $hash. No files changed."
    }
    $compiler = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe", "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $compiler) { throw 'Windows .NET Framework C# compiler not found. See the optional SDK project.' }
    if (-not (Test-Path -LiteralPath $source)) { throw 'Native source file missing. Extract the whole repository ZIP.' }
    $build = Join-Path $PSScriptRoot 'build'
    New-Item -ItemType Directory -Force -Path $build | Out-Null
    $pkg = Join-Path $build 'lib.harmony.2.3.6.nupkg'
    $dependencyDir = Join-Path $build 'harmony-2.3.6'
    $harmony = Join-Path $dependencyDir 'lib\net48\0Harmony.dll'
    if (-not (Test-Path -LiteralPath $harmony)) {
        Write-Host 'The native window hooks require the MIT-licensed Lib.Harmony 2.3.6 package from official NuGet.org.'
        $consent = Read-Host 'Download this package? Type YES to continue'
        if ($consent -cne 'YES') { throw 'Dependency download declined. No installed files changed.' }
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/lib.harmony/2.3.6/lib.harmony.2.3.6.nupkg' -OutFile $pkg
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        if (Test-Path -LiteralPath $dependencyDir) { Remove-Item -LiteralPath $dependencyDir -Recurse -Force }
        [IO.Compression.ZipFile]::ExtractToDirectory($pkg, $dependencyDir)
    }
    if (-not (Test-Path -LiteralPath $harmony)) { throw 'Expected net48 Harmony assembly missing from package.' }
    $output = Join-Path $build 'FrameworkExpansion.dll'
    $log = Join-Path $build 'compiler.log'
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Force }
    $refs = Get-ChildItem -LiteralPath $managed -Filter '*.dll' | Where-Object {
        $_.Name -match '^(mscorlib\.dll|System(\..+)?\.dll|Assembly-CSharp(-firstpass)?\.dll|UnityEngine(\..+)?\.dll|Unity\.TextMeshPro\.dll|DOTween.*\.dll|com\.rlabrecque\.steamworks\.net\.dll)$'
    }
    $arguments = @('/nologo','/noconfig','/nostdlib+','/target:library','/optimize+',"/out:$output", "/reference:$harmony")
    $arguments += @($refs | ForEach-Object { '/reference:' + $_.FullName })
    $arguments += $source
    Write-Host 'Compiling native UI integration against BetaSteam 2.0.8...'
    $ErrorActionPreference = 'Continue'
    & $compiler @arguments 2>&1 | Tee-Object -FilePath $log
    $exitCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($exitCode -ne 0 -or -not (Test-Path -LiteralPath $output)) {
        throw "Compilation failed. No installed files changed. Send the log: $log"
    }
    Write-Host "Compiled DLL: $output" -ForegroundColor Green
    if ($BuildOnly) { exit 0 }
    Write-Host 'Experimental build. Use a disposable save only; cancel old pilot tasks before replacing it.'
    $answer = Read-Host 'Close Software Inc. Install this native DLL now? Type YES to install'
    if ($answer -cne 'YES') { exit 0 }
    if (Get-Process -Name 'Software Inc','SoftwareInc' -ErrorAction SilentlyContinue) { throw 'Close the game and run the script again.' }
    $target = Join-Path $GameDir 'DLLMods\FrameworkExpansion'
    $backup = Join-Path $build ('backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    if (Test-Path -LiteralPath $target) { Move-Item -LiteralPath $target -Destination $backup }
    try {
        $lib = Join-Path $target 'lib'
        New-Item -ItemType Directory -Force -Path $lib | Out-Null
        Copy-Item -LiteralPath $output -Destination (Join-Path $target 'FrameworkExpansion.dll')
        Copy-Item -LiteralPath $harmony -Destination (Join-Path $lib '0Harmony.dll')
        Get-ChildItem -LiteralPath $dependencyDir -File | Where-Object { $_.Name -match '^(LICENSE|COPYING|NOTICE)' } |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $lib }
    } catch {
        if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
        if (Test-Path -LiteralPath $backup) { Move-Item -LiteralPath $backup -Destination $target }
        throw
    }
    Write-Host "Installed $target. Prior mod directory (if any) backed up in $backup."
    Write-Host 'Restart, enable the mod, load a disposable save, and open Your Releases > Frameworks > Update.'
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
