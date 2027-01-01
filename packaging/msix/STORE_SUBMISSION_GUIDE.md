# Microsoft Store Submission Guide — Ezhuth (എഴുത്ത്)

Microsoft signs MSIX packages with its own Store certificate, so users install Ezhuth with **zero "Unknown Publisher" or SmartScreen warnings** — without buying a code-signing certificate.

## 1. Reserve Ezhuth in Microsoft Partner Center
1. Sign in to [Microsoft Partner Center](https://partner.microsoft.com/dashboard) → **Apps and games** → **New product** → **MSIX or PWA app**.
2. Reserve the name **Ezhuth** (or *Ezhuth Malayalam & English*).
3. Open **Product management → Product identity** and note three exact values:
   - **Package/Identity/Name** (e.g., `12345BlueMoonfoundation.Ezhuth`)
   - **Package/Identity/Publisher** (e.g., `CN=XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX`)
   - **Package/Properties/PublisherDisplayName** (e.g., `Blue Moon foundation`)

## 2. Configure GitHub Secrets (Automatic MSIX Builds)
Add these optional repository secrets in **GitHub → Settings → Secrets and variables → Actions**:
- `STORE_IDENTITY_NAME` → Package/Identity/Name from Partner Center
- `STORE_PUBLISHER_CN` → Package/Identity/Publisher from Partner Center
- `STORE_PUBLISHER_DISPLAY_NAME` → PublisherDisplayName from Partner Center

Every `v*` tag push will then automatically build **`Ezhuth-Store.msix`** compiled with `/define:STORE_BUILD` (which hides the GitHub self-updater to satisfy Microsoft Store policy 10.2.5 and uses writable `%LOCALAPPDATA%\Ezhuth\` paths).

## 3. Upload & Submit
1. Download **`Ezhuth-Store.msix`** from your GitHub Release (or Actions artifacts).
2. In Partner Center, start a submission → **Packages** → upload `Ezhuth-Store.msix`.
3. Under **Properties → Category**, select **Productivity** (subcategory: *Office & Productivity* or *Utilities & tools*).
4. Under **Submission options → Notes for certification**, include:
   > *Ezhuth is a free, open-source (MIT) Malayalam and English typing utility and Unicode text editor. It uses a Windows low-level keyboard hook (`WH_KEYBOARD_LL`) solely to transliterate keystrokes into Malayalam Unicode characters in real time. No keystrokes or user data are ever logged or transmitted. The `runFullTrust` capability is required for desktop keyboard transliteration and file association support.*
