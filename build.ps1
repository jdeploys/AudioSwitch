param([switch]$Stage, [switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (!$msbuild) { throw 'Install MSBuild from Visual Studio Build Tools.' }
$config = if ($Test) { 'Tests' } else { 'Release' }
$options = @()
if (!(Test-Path "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\mscorlib.dll")) {
    $runtime = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $options += "/p:FrameworkPathOverride=$runtime"
}
& $msbuild AudioSwitch.csproj /nologo /v:minimal "/p:Configuration=$config" @options
if ($LASTEXITCODE) { throw 'Build failed' }
if ($Test) {
    & .\bin\Tests\Regression.exe
    if ($LASTEXITCODE) { throw 'Regression tests failed' }
} elseif (!$Stage) {
    Copy-Item bin\Release\AudioSwitch.exe bin\AudioSwitch.exe -Force
}
