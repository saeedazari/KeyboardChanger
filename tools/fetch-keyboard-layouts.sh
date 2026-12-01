#!/usr/bin/env bash
# Re-downloads the Windows keyboard layout tables used by KeyboardChanger.
# Requires network access; the application itself never does.
set -euo pipefail

cd "$(dirname "$0")/../resources/keyboard-layouts"

for layout in kbdus kbdfar kbdfa; do
    echo "Downloading ${layout}.xml ..."
    # --ssl-no-revoke works around machines where the schannel revocation
    # server is unreachable; remove it if your network does not need it.
    curl -fsSL --ssl-no-revoke -o "${layout}.xml" "https://kbdlayout.info/${layout}/download/xml"
done

echo "Updated:"
ls -l kbdus.xml kbdfar.xml kbdfa.xml
