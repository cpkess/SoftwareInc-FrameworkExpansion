param([string]$GameDir)
$ErrorActionPreference = 'Stop'
try {
    if (-not $GameDir) {
        $GameDir = Read-Host 'Paste the Software Inc game folder (Steam > Manage > Browse local files)'
    }
    $GameDir = $GameDir.Trim().Trim('"')
    $managed = Join-Path $GameDir 'Software Inc_Data\Managed'
    $source = Join-Path $PSScriptRoot 'FrameworkExpansion.cs'
    $required = @('mscorlib.dll','System.dll','System.Core.dll','Assembly-CSharp.dll','Assembly-CSharp-firstpass.dll','UnityEngine.CoreModule.dll','UnityEngine.IMGUIModule.dll')
    foreach ($name in $required) {
        if (-not (Test-Path -LiteralPath (Join-Path $managed $name))) { throw "Missing game reference: $name in $managed" }
    }
    if (-not (Test-Path -LiteralPath $source)) { throw 'FrameworkExpansion.cs must be alongside this script.' }
    $candidates = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe", "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe")
    $compiler = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $compiler) { throw 'Windows .NET Framework C# compiler not found. Use the optional SDK project instead.' }
    $build = Join-Path $PSScriptRoot 'build'
    New-Item -ItemType Directory -Force -Path $build | Out-Null
    $output = Join-Path $build 'FrameworkExpansion.dll'
    $log = Join-Path $build 'compiler.log'
    $refs = Get-ChildItem -LiteralPath $managed -Filter '*.dll' | Where-Object {
        $_.Name -match '^(mscorlib\.dll|System(\..+)?\.dll|Assembly-CSharp(-firstpass)?\.dll|UnityEngine(\..+)?\.dll|Unity\.TextMeshPro\.dll|DOTween.*\.dll|com\.rlabrecque\.steamworks\.net\.dll)$'
    }
    $arguments = @('/nologo','/noconfig','/nostdlib+','/target:library','/optimize+',"/out:$output")
    $arguments += @($refs | ForEach-Object { '/reference:' + $_.FullName })
    $arguments += $source
    Write-Host 'Compiling with explicit Unity IMGUI and game references...'
    $ErrorActionPreference = 'Continue'
    & $compiler @arguments 2>&1 | Tee-Object -FilePath $log
    $exitCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($exitCode -ne 0 -or -not (Test-Path -LiteralPath $output)) {
        throw "Compilation failed. No installed files changed. Send the compiler log: $log"
    }
    Write-Host "Compiled DLL: $output" -ForegroundColor Green
    Write-Host 'Close Software Inc before installing. Use only a disposable save.'
    $answer = Read-Host 'Install this DLL now? Type YES to install'
    if ($answer -ceq 'YES') {
        if (Get-Process -Name 'Software Inc','SoftwareInc' -ErrorAction SilentlyContinue) { throw 'Close the game and run this script again.' }
        $target = Join-Path $GameDir 'DLLMods\FrameworkExpansion'
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        $backup = Join-Path $build ('backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        foreach ($name in @('FrameworkExpansion.cs','FrameworkExpansion.dll')) {
            $old = Join-Path $target $name
            if (Test-Path -LiteralPath $old) { Move-Item -LiteralPath $old -Destination $backup }
        }
        Copy-Item -LiteralPath $output -Destination $target
        Write-Host "Installed $target\FrameworkExpansion.dll. Prior files backed up in $backup."
    }
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
