#!/bin/zsh
set -euo pipefail

if [[ $# -ne 2 ]]; then
    print -u2 'Usage: create_macos_installer_dmg.sh APP OUTPUT_DMG'
    exit 2
fi

app="$1"
output="$2"
[[ -d "$app" && ! -e "$output" ]] || { print -u2 'App missing or output already exists'; exit 1; }

work="$(mktemp -d "${TMPDIR:-/tmp/}swordsman-dmg.XXXXXXXX")"
image="$work/installer.sparseimage"
mount="$work/mount"
mounted=0
cleanup() {
    if (( mounted )); then hdiutil detach "$mount" -quiet || true; fi
    /bin/rm -rf "$work"
}
trap cleanup EXIT

mkdir -p "$mount"
hdiutil create -quiet -size 6g -fs HFS+ -volname 'Swordsman Installer' -type SPARSE "$image"
hdiutil attach -quiet -readwrite -noverify -nobrowse -mountpoint "$mount" "$image"
mounted=1
ditto "$app" "$mount/${app:t}"
ln -s /Applications "$mount/Applications"

# Finder writes the icon layout and window bounds into the mounted volume's .DS_Store.
osascript - "$mount" "${app:t}" <<'APPLESCRIPT'
on run argv
    set mountPath to item 1 of argv
    set appName to item 2 of argv
    tell application "Finder"
        set diskFolder to folder (POSIX file mountPath as alias)
        open diskFolder
        set current view of container window of diskFolder to icon view
        set toolbar visible of container window of diskFolder to false
        set statusbar visible of container window of diskFolder to false
        set bounds of container window of diskFolder to {160, 120, 920, 640}
        set icon size of icon view options of container window of diskFolder to 192
        set arrangement of icon view options of container window of diskFolder to not arranged
        set position of item appName of diskFolder to {195, 245}
        set position of item "Applications" of diskFolder to {555, 245}
        close container window of diskFolder
    end tell
end run
APPLESCRIPT

sync
hdiutil detach "$mount" -quiet
mounted=0
hdiutil convert -quiet "$image" -format UDZO -imagekey zlib-level=9 -o "$output"
hdiutil verify "$output" > /dev/null
