# Optional helper to open official Swathanthra Malayalam Computing (SMC) & Google Fonts pages
# for additional open-source Malayalam fonts beyond the 16 fonts already bundled offline in .\fonts\
$catalogPath = Join-Path $PSScriptRoot "fonts\FONTS_CATALOG.json"
if (-not (Test-Path $catalogPath)) {
    Write-Error "FONTS_CATALOG.json not found."
    exit 1
}
$catalog = Get-Content $catalogPath -Raw | ConvertFrom-Json
Write-Host "=== Bundled Offline Fonts (already installed by install_ezhuth.bat) ===" -ForegroundColor Cyan
Write-Host "Malayalam:" ($catalog.bundled_offline_fonts.malayalam.family -join ", ")
Write-Host "English:  " ($catalog.bundled_offline_fonts.english.family -join ", ")
Write-Host ""
Write-Host "=== Optional Online Open-Source Malayalam Fonts (SMC & Google Fonts) ===" -ForegroundColor Green
$i = 1
foreach ($f in $catalog.optional_online_malayalam_fonts) {
    Write-Host ("{0,2}. {1} ({2} - {3}) -> {4}" -f $i, $f.family, $f.source, $f.license, $f.url)
    $i++
}
Write-Host ""
$choice = Read-Host "Enter a number to open its official download page in your browser (or press Enter to exit)"
if ($choice -match '^\d+$') {
    $idx = [int]$choice - 1
    if ($idx -ge 0 -and $idx -lt $catalog.optional_online_malayalam_fonts.Count) {
        Start-Process $catalog.optional_online_malayalam_fonts[$idx].url
    }
}
