#!/bin/zsh
set -euo pipefail

repo_root="${0:A:h:h}"
app="$repo_root/Builds/macOS/Release/Swordsman-Heavens-Fall.app"
entitlements="$repo_root/scripts/macos-release.entitlements"
identity='Developer ID Application: Hangzhou IdeaBox Technology Co., Ltd. (C2EN8G3ZSM)'

if [[ $# -eq 1 && "$1" == sign ]]; then
    mode=sign
elif [[ $# -eq 1 && "$1" == notarize ]]; then
    mode=notarize
    profile=swordsman-release
elif [[ $# -eq 2 && "$1" == notarize && -n "$2" ]]; then
    mode=notarize
    profile="$2"
else
    print -u2 'Usage: package_macos_release.sh sign | notarize [existing-notarytool-keychain-profile]'
    exit 2
fi
[[ -d "$app" ]] || { print -u2 "Release app missing: $app"; exit 1; }
plist="$app/Contents/Info.plist"
version="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$plist")"
build="$(/usr/libexec/PlistBuddy -c 'Print :SwordsmanDisplayBuild' "$plist")"
internal_build="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleVersion' "$plist")"
[[ "$version" =~ '^[0-9]+\.[0-9]+\.[0-9]+$' && "$build" =~ '^[1-9][0-9]*$' && "$internal_build" =~ '^[1-9][0-9]*\.[0-9]+\.[1-9][0-9]*$' ]] || {
    print -u2 'Invalid Release version or build'; exit 1
}
base="Swordsman-Heavens-Fall_macOS_direct_v${version}_b${build}_universal"
dmg="$repo_root/Builds/macOS/Release/$base.dmg"
pending_dmg="$repo_root/Builds/macOS/Release/$base.pending-notarization.dmg"
[[ ! -e "$dmg" ]] || { print -u2 "Release DMG already exists: $dmg"; exit 1; }

[[ "$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$plist")" == 'com.ideaboxapps.swordsman' ]]
[[ "$(/usr/libexec/PlistBuddy -c 'Print :SUFeedURL' "$plist")" == 'https://updates.swordsmen.ai/macOS/direct/appcast.xml' ]]
[[ -n "$(/usr/libexec/PlistBuddy -c 'Print :SUPublicEDKey' "$plist")" ]]
[[ "$(lipo -archs "$app/Contents/MacOS/Swordsman")" == *x86_64* ]]
[[ "$(lipo -archs "$app/Contents/MacOS/Swordsman")" == *arm64* ]]

if [[ "$mode" == sign ]]; then
    [[ ! -e "$pending_dmg" ]] || { print -u2 "Pending DMG already exists: $pending_dmg"; exit 1; }
    # Sign nested code first, then seal the application. The Keychain keeps the private key.
    sparkle="$app/Contents/Frameworks/Sparkle.framework"
    [[ -d "$sparkle" ]] || { print -u2 'Release Sparkle.framework missing'; exit 1; }
    codesign --force --timestamp --options runtime --sign "$identity" "$sparkle/Versions/B/XPCServices/Installer.xpc"
    codesign --force --timestamp --options runtime --preserve-metadata=entitlements --sign "$identity" "$sparkle/Versions/B/XPCServices/Downloader.xpc"
    codesign --force --timestamp --options runtime --sign "$identity" "$sparkle/Versions/B/Autoupdate"
    codesign --force --timestamp --options runtime --sign "$identity" "$sparkle/Versions/B/Updater.app"
    codesign --force --timestamp --options runtime --sign "$identity" "$sparkle"
    for dylib in "$app"/Contents/Frameworks/*.dylib; do
        codesign --force --timestamp --options runtime --sign "$identity" "$dylib"
    done
    codesign --force --timestamp --options runtime --sign "$identity" "$app/Contents/Plugins/libSwordsmanFirebaseAnalytics.dylib"
    codesign --force --timestamp --options runtime --sign "$identity" "$app/Contents/Plugins/libSwordsmanMenuBar.dylib"
    codesign --force --timestamp --options runtime --entitlements "$entitlements" --sign "$identity" "$app"
    codesign --verify --deep --strict --verbose=2 "$app"
    "$repo_root/scripts/create_macos_installer_dmg.sh" "$app" "$pending_dmg"
    codesign --force --timestamp --sign "$identity" "$pending_dmg"
    shasum -a 256 "$pending_dmg"
    exit 0
fi

[[ -e "$pending_dmg" ]] || { print -u2 "Pending DMG missing: $pending_dmg"; exit 1; }
hdiutil verify "$pending_dmg" > /dev/null
clash_config="$HOME/Library/Application Support/io.github.clash-verge-rev.clash-verge-rev/clash-verge.yaml"
if [[ -f "$clash_config" ]]; then
    tun_enabled="$(awk '/^tun:/ { in_tun=1; next } in_tun && /^[^[:space:]]/ { exit } in_tun && /^[[:space:]]+enable:/ { print $2; exit }' "$clash_config")"
    [[ "$tun_enabled" != true ]] || { print -u2 'Clash TUN is enabled; refusing Apple notarization through a possible proxy'; exit 1; }
fi
wifi_service='Wi-Fi'
web_proxy_state="$(networksetup -getwebproxy "$wifi_service" | awk '/^Enabled:/ {print $2; exit}')"
secure_proxy_state="$(networksetup -getsecurewebproxy "$wifi_service" | awk '/^Enabled:/ {print $2; exit}')"
socks_proxy_state="$(networksetup -getsocksfirewallproxy "$wifi_service" | awk '/^Enabled:/ {print $2; exit}')"
for state in "$web_proxy_state" "$secure_proxy_state" "$socks_proxy_state"; do
    [[ "$state" == Yes || "$state" == No ]] || { print -u2 'Cannot read Wi-Fi proxy state'; exit 1; }
done
restore_wifi_proxy() {
    networksetup -setwebproxystate "$wifi_service" "$([[ "$web_proxy_state" == Yes ]] && print on || print off)" >/dev/null
    networksetup -setsecurewebproxystate "$wifi_service" "$([[ "$secure_proxy_state" == Yes ]] && print on || print off)" >/dev/null
    networksetup -setsocksfirewallproxystate "$wifi_service" "$([[ "$socks_proxy_state" == Yes ]] && print on || print off)" >/dev/null
}
trap restore_wifi_proxy EXIT
networksetup -setwebproxystate "$wifi_service" off
networksetup -setsecurewebproxystate "$wifi_service" off
networksetup -setsocksfirewallproxystate "$wifi_service" off
print -u2 'Apple notarization: DIRECT (Wi-Fi system proxy off, Clash TUN off); proxy settings restore on exit'
env -u HTTP_PROXY -u HTTPS_PROXY -u ALL_PROXY -u http_proxy -u https_proxy -u all_proxy \
    xcrun notarytool submit "$pending_dmg" --keychain-profile "$profile" --wait
xcrun stapler staple "$pending_dmg"
xcrun stapler validate "$pending_dmg"
spctl --assess --type execute --verbose=2 "$app"
spctl --assess --type open --context context:primary-signature --verbose=2 "$pending_dmg"
mv "$pending_dmg" "$dmg"
shasum -a 256 "$dmg"
