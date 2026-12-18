<#
.SYNOPSIS
  Signs Ezhuth.exe and EzhuthEditor.exe with a local Authenticode Code Signing certificate
  for "Blue Moon foundation" and removes Windows Mark-of-the-Web (Zone.Identifier) flags.
#>
param(
    [string]$TargetDir = $PSScriptRoot
)

$ErrorActionPreference = "SilentlyContinue"
$subject = "CN=Blue Moon foundation"

# 1. Remove Mark-of-the-Web (Zone.Identifier) from extracted files to avoid SmartScreen prompts
Get-ChildItem -Path $TargetDir -Recurse -File | Unblock-File

# 2. Reuse or create a Code Signing certificate for "Blue Moon foundation" in CurrentUser\My
$cert = Get-ChildItem -Path Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object { $_.Subject -eq $subject -and $_.NotAfter -gt (Get-Date).AddDays(30) } |
    Select-Object -First 1

if (-not $cert) {
    $cert = New-SelfSignedCertificate `
        -Type CodeSigningCert `
        -Subject $subject `
        -FriendlyName "Blue Moon foundation (Ezhuth Open Source)" `
        -CertStoreLocation "Cert:\CurrentUser\My" `
        -NotAfter (Get-Date).AddYears(5)
}

if ($cert) {
    # Trust the certificate for the current user (TrustedPublisher + Root)
    foreach ($storeName in @("Root", "TrustedPublisher")) {
        $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName, "CurrentUser")
        $store.Open("ReadWrite")
        $exists = $store.Certificates | Where-Object { $_.Thumbprint -eq $cert.Thumbprint }
        if (-not $exists) { $store.Add($cert) }
        $store.Close()
    }

    # Sign Ezhuth.exe and EzhuthEditor.exe
    foreach ($exe in @("Ezhuth.exe", "EzhuthEditor.exe")) {
        $exePath = Join-Path $TargetDir $exe
        if (Test-Path $exePath) {
            $sig = Set-AuthenticodeSignature -FilePath $exePath -Certificate $cert -HashAlgorithm SHA256
            Write-Host ("[SIGNED] {0} -> Publisher: Blue Moon foundation ({1})" -f $exe, $sig.Status) -ForegroundColor Green
        }
    }
} else {
    Write-Host "[INFO] Could not create local code signing certificate; binaries remain unsigned." -ForegroundColor Yellow
}
