#!/bin/zsh
set -euo pipefail

repo_root="${0:A:h:h}"
version=2.10.1
archive="$repo_root/Builds/Tools/Sparkle/$version/Sparkle-$version.tar.xz"
framework="$repo_root/Builds/Tools/Sparkle/$version/Sparkle.framework"
expected_sha=1a856d2a9edb8e628de88121d7be04cf0e2167f8641650b78fca00b14244cf27

mkdir -p "${archive:h}"
if [[ ! -f "$archive" ]]; then
    curl -fsSL --retry 3 -o "$archive" "https://github.com/sparkle-project/Sparkle/releases/download/$version/Sparkle-$version.tar.xz"
fi
actual_sha="$(shasum -a 256 "$archive" | awk '{print $1}')"
[[ "$actual_sha" == "$expected_sha" ]] || { print -u2 'Sparkle archive SHA-256 mismatch'; exit 1; }
if [[ ! -f "$framework/Versions/B/Sparkle" ]]; then
    tar -xJf "$archive" -C "${archive:h}"
fi
[[ -x "${archive:h}/bin/sign_update" && -f "$framework/Versions/B/Headers/Sparkle.h" ]] || {
    print -u2 'Sparkle distribution is incomplete'; exit 1
}
