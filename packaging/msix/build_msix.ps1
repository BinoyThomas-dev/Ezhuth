param(
    [string]$IdentityName = "",
    [string]$PublisherCN = "",
    [string]$PublisherDisplayName = "",
    [string]$Version = "1.8.0.0",
    [string]$OutFile = "Ezhuth-Store.msix"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$stage = Join-Path $root "msix_stage"

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $stage "Assets") | Out-Null

# Locate .NET Framework 4.x C# compiler
$csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    throw "csc.exe (.NET Framework 4.x) not found!"
}

Write-Host "[1/4] Compiling Store-compliant binaries (/define:STORE_BUILD)..."
& $csc /nologo /target:winexe /optimize+ /define:STORE_BUILD /win32icon:"$root\Ezhuth.ico" /out:"$stage\Ezhuth.exe" `
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Configuration.dll `
    "$root\src\AssemblyInfo.cs" "$root\src\EzhuthEngine.cs" "$root\src\EzhuthFeatures.cs" "$root\src\Ezhuth.cs"
if ($LASTEXITCODE -ne 0) { throw "Failed compiling Store Ezhuth.exe" }

& $csc /nologo /target:winexe /optimize+ /define:STORE_BUILD /win32icon:"$root\Ezhuth.ico" /out:"$stage\EzhuthEditor.exe" `
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Configuration.dll `
    "$root\src\AssemblyInfo.cs" "$root\src\EzhuthEngine.cs" "$root\src\EzhuthFeatures.cs" "$root\src\EzhuthEditor.cs"
if ($LASTEXITCODE -ne 0) { throw "Failed compiling Store EzhuthEditor.exe" }

Write-Host "[2/4] Staging runtime assets, layouts, dictionaries, and fonts..."
Copy-Item -Path "$root\Ezhuth.exe.config", "$root\EzhuthEditor.exe.config", "$root\Ezhuth.ico", "$root\Ezhuth.svg", "$root\Ezhuth.png", "$root\BASE.INI", "$root\Ignore.txt", "$root\UnicodetoASCIIML.txt", "$root\Script.pdf", "$root\Inscript.pdf", "$root\README.md", "$root\CHANGELOG.md", "$root\LICENSE", "$root\snippets.ini" -Destination $stage -Force
Copy-Item -Path "$root\MalayalamUnicode*.ini" -Destination $stage -Force
Copy-Item -Path "$root\convertor", "$root\dict", "$root\fonts" -Destination $stage -Recurse -Force
Copy-Item -Path "$PSScriptRoot\Assets\*" -Destination (Join-Path $stage "Assets") -Force

# Copy and patch AppxManifest.xml
$manifest = Get-Content -Path "$PSScriptRoot\AppxManifest.xml" -Raw -Encoding UTF8
if ($IdentityName -ne "") { $manifest = $manifest -replace 'Name="BlueMoonFoundation\.Ezhuth"', ('Name="' + [System.Security.SecurityElement]::Escape($IdentityName) + '"') }
if ($PublisherCN -ne "") { $manifest = $manifest -replace 'Publisher="CN=REPLACE_WITH_PARTNER_CENTER_PUBLISHER_CN"', ('Publisher="' + [System.Security.SecurityElement]::Escape($PublisherCN) + '"') }
if ($PublisherDisplayName -ne "") { $manifest = $manifest -replace '<PublisherDisplayName>[^<]+</PublisherDisplayName>', ('<PublisherDisplayName>' + [System.Security.SecurityElement]::Escape($PublisherDisplayName) + '</PublisherDisplayName>') }
$manifest = $manifest -replace 'Version="[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+"', ('Version="' + $Version + '"')
Set-Content -Path (Join-Path $stage "AppxManifest.xml") -Value $manifest -Encoding UTF8

Write-Host "[3/4] Locating Windows SDK makeappx.exe..."
$makeappx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
if (-not $makeappx) {
    throw "Windows SDK makeappx.exe not found! Install Windows 10/11 SDK or build via GitHub Actions."
}

$outPath = Join-Path $root $OutFile
if (Test-Path $outPath) { Remove-Item $outPath -Force }
Write-Host "[4/4] Packing $outPath ..."
& $makeappx pack /d $stage /p $outPath /o
if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed!" }

Remove-Item $stage -Recurse -Force
Write-Host "[SUCCESS] Built $outPath"
