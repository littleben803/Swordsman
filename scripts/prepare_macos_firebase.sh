#!/bin/zsh
set -euo pipefail

repo_root="${0:A:h:h}"
sdk_root="$repo_root/Builds/Tools/Firebase"
package="$repo_root/scripts/firebase-analytics"
scratch="$sdk_root/swiftpm"
config="$sdk_root/GoogleService-Info.plist"
library="$sdk_root/libSwordsmanFirebaseAnalytics.dylib"
resources="$sdk_root/resource-bundles"

[[ -f "$config" ]] || { print -u2 'Firebase Apple app configuration missing'; exit 1; }
/usr/bin/plutil -lint "$config" > /dev/null
bundle_id="$(/usr/libexec/PlistBuddy -c 'Print :BUNDLE_ID' "$config")"
[[ "$bundle_id" == 'com.ideaboxapps.swordsman' ]] || {
    print -u2 'Firebase configuration Bundle ID does not match macOS Release'; exit 1
}

if ! swift build --package-path "$package" --scratch-path "$scratch" --configuration release \
    --arch arm64 --arch x86_64 > "$sdk_root/build-universal.log" 2>&1; then
    rg 'error:' "$sdk_root/build-universal.log" | tail -12 >&2 || true
    print -u2 'Firebase native bridge build failed; see ignored build-universal.log'
    exit 1
fi
bin_path="$(swift build --package-path "$package" --scratch-path "$scratch" \
    --configuration release --arch arm64 --arch x86_64 --show-bin-path)"
source_library="$bin_path/libSwordsmanFirebaseAnalytics.dylib"
[[ -f "$source_library" ]] || { print -u2 'Firebase native bridge output missing'; exit 1; }
archs="$(lipo -archs "$source_library")"
[[ "$archs" == *arm64* && "$archs" == *x86_64* ]] || {
    print -u2 'Firebase native bridge must contain arm64 and x86_64'; exit 1
}
/usr/bin/ditto "$source_library" "$library"
/usr/bin/install_name_tool -id '@rpath/libSwordsmanFirebaseAnalytics.dylib' "$library"
bundles=("$bin_path"/*.bundle(N))
(( ${#bundles} > 0 )) || { print -u2 'Firebase native resource bundles missing'; exit 1; }
[[ ! -d "$resources" ]] || /bin/rm -r "$resources"
/bin/mkdir -p "$resources"
for bundle in "${bundles[@]}"; do
    /usr/bin/ditto "$bundle" "$resources/${bundle:t}"
done
print 'Firebase native bridge ready (arm64 x86_64)'
