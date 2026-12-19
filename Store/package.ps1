[CmdletBinding(DefaultParameterSetName='Store')]
param(
    [Parameter(Mandatory,ParameterSetName='Preview')][switch]$Preview,
    [Parameter(Mandatory,ParameterSetName='Store')][string]$IdentityName,
    [Parameter(Mandatory,ParameterSetName='Store')][string]$Publisher,
    [Parameter(Mandatory,ParameterSetName='Store')][string]$PublisherDisplayName,
    [Parameter(Mandatory,ParameterSetName='Store')][string]$DisplayName,
    [version]$Version = '1.0.0.0'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if ($Version.Major -lt 1 -or $Version.Revision -ne 0) { throw 'Use Major.Minor.Build.0 with Major >= 1.' }
$sdk = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
$packer = Get-ChildItem "$sdk\*\x64\makeappx.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1
if (!$packer) { throw 'Windows SDK MakeAppx.exe is required.' }
[xml]$xml = Get-Content "$PSScriptRoot\AppxManifest.xml" -Raw -Encoding UTF8
$pkg = $xml.Package
$pkg.Identity.Version = $Version.ToString()
$mode = 'Store'
if ($Preview) {
    $mode = 'Preview'
} else {
    if (!$IdentityName.Trim() -or !$PublisherDisplayName.Trim() -or !$DisplayName.Trim() -or
        $Publisher -notmatch '^CN=.+' -or $IdentityName -eq $pkg.Identity.Name -or $Publisher -eq $pkg.Identity.Publisher) {
        throw 'Enter the actual Partner Center product identity and reserved name.'
    }
    $pkg.Identity.Name = $IdentityName
    $pkg.Identity.Publisher = $Publisher
    $pkg.Properties.DisplayName = $DisplayName
    $pkg.Properties.PublisherDisplayName = $PublisherDisplayName
    $pkg.Applications.Application.VisualElements.DisplayName = $DisplayName
}

& "$root\build.ps1" -Stage
$out = Join-Path $root "bin\Store\$mode"
$stage = Join-Path $out ([guid]::NewGuid().ToString())
$assets = New-Item -ItemType Directory -Path "$stage\Assets" -Force
$xml.Save("$stage\AppxManifest.xml")
Copy-Item -LiteralPath "$root\bin\Release\AudioSwitch.exe","$root\LICENSE","$root\PRIVACY.md" -Destination $stage

# Draw the tray headphone mark at each size without resampling a small icon.
Add-Type -AssemblyName System.Drawing
function Write-AudioSwitchLogo([string]$Path, [int]$Size) {
    $image = [Drawing.Bitmap]::new($Size,$Size)
    $canvas = [Drawing.Graphics]::FromImage($image)
    $background = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(88,101,242))
    $pen = [Drawing.Pen]::new([Drawing.Color]::White,3)
    try {
        $canvas.SmoothingMode = 'AntiAlias'
        $canvas.ScaleTransform($Size/32.0,$Size/32.0)
        $canvas.FillEllipse($background,0,0,32,32)
        $canvas.DrawArc($pen,7,7,18,18,180,180)
        $canvas.FillRectangle([Drawing.Brushes]::White,6,16,6,8)
        $canvas.FillRectangle([Drawing.Brushes]::White,20,16,6,8)
        $image.Save($Path,[Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $pen.Dispose()
        $background.Dispose()
        $canvas.Dispose()
        $image.Dispose()
    }
}
Write-AudioSwitchLogo "$assets\StoreLogo.png" 50
Write-AudioSwitchLogo "$assets\Square44.png" 44
Write-AudioSwitchLogo "$assets\Square150.png" 150
Write-AudioSwitchLogo "$out\StoreLogo-1080.png" 1080
$file = "$out\AudioSwitch-$mode-$Version-x64.msix"
& $packer.FullName pack /d $stage /p $file /o
if ($LASTEXITCODE) { throw 'MakeAppx pack failed' }
$check = "$stage-unpacked"
& $packer.FullName unpack /p $file /d $check
if ($LASTEXITCODE) { throw 'MakeAppx unpack failed' }
foreach ($entry in Get-ChildItem -LiteralPath $stage -Recurse -File) {
    $relative = $entry.FullName.Substring($stage.Length+1)
    if ((Get-FileHash $entry.FullName).Hash -ne (Get-FileHash "$check\$relative").Hash) {
        throw "Package verification failed for $relative"
    }
}
if ($Preview) { Write-Warning 'Local preview only. Do not submit or distribute.' }
Write-Output $file
