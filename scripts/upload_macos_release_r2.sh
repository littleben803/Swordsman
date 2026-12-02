#!/bin/zsh
set -euo pipefail

# Publish the notarized macOS Release DMG before switching the Sparkle feed.
# R2 credentials come from the caller's existing rclone environment/config.
repo_root="${0:A:h:h}"
release_dir="$repo_root/Builds/macOS/Release"
app="$release_dir/Swordsman-Heavens-Fall.app"
plist="$app/Contents/Info.plist"
remote_dir='r2:swordsman-updates/macOS/direct'
public_base='https://updates.swordsmen.ai/macOS/direct'
if [[ -t 2 ]]; then
    color_reset=$'\e[0m'
    color_green=$'\e[1;32m'
    color_red=$'\e[1;31m'
    color_yellow=$'\e[1;33m'
    color_cyan=$'\e[1;36m'
else
    color_reset='' color_green='' color_red='' color_yellow='' color_cyan=''
fi
status() { print -u2 -r -- "[$(date '+%H:%M:%S')] $*"; }
error_status() { status "${color_red}$*${color_reset}"; }
run_with_heartbeat() {
    local label="$1" elapsed=0 process_id
    shift
    "$@" &
    process_id=$!
    while kill -0 "$process_id" 2>/dev/null; do
        sleep 10
        elapsed=$((elapsed + 10))
        if kill -0 "$process_id" 2>/dev/null; then
            status "$label 仍在运行（已用 ${elapsed} 秒）…"
        fi
    done
    wait "$process_id"
}

[[ $# -eq 0 ]] || { print -u2 'Usage: scripts/upload_macos_release_r2.sh'; exit 2; }
[[ -f "$plist" ]] || { print -u2 'Release app is missing'; exit 1; }
command -v rclone >/dev/null || { print -u2 'rclone is not available'; exit 1; }

version="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "$plist")"
build="$(/usr/libexec/PlistBuddy -c 'Print :SwordsmanDisplayBuild' "$plist")"
internal="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleVersion' "$plist")"
[[ "$version" =~ '^[0-9]+\.[0-9]+\.[0-9]+$' && "$build" =~ '^[1-9][0-9]*$' ]] || {
    print -u2 'Invalid Release display version'; exit 1
}
dmg_name="Swordsman-Heavens-Fall_macOS_direct_v${version}_b${build}_universal.dmg"
dmg="$release_dir/$dmg_name"
feed="$release_dir/appcast.xml"
[[ -f "$dmg" ]] || { print -u2 "Notarized DMG is missing: $dmg"; exit 1; }
new_bytes="$(stat -f '%z' "$dmg")"
dmg_gb="$(LC_ALL=C awk -v bytes="$new_bytes" 'BEGIN {printf "%.2f", bytes / 1000000000}')"
status "[1/7] 正在校验公证 DMG（${dmg_gb} GB，${new_bytes} 字节）…"
run_with_heartbeat '公证 DMG 校验' spctl --assess --type open --context context:primary-signature "$dmg"

# Regenerate the feed from this exact notarized DMG. The helper verifies its
# Sparkle EdDSA signature locally and keeps secrets in the existing Keychain.
status '[2/7] 正在生成并验证 Sparkle appcast（需要再次读取整个 DMG）…'
run_with_heartbeat 'Sparkle appcast 签名' python3 "$repo_root/scripts/create_macos_appcast.py" "$dmg"

python3 - "$plist" "$feed" "$dmg_name" "$new_bytes" "$internal" <<'PY'
import plistlib, sys, xml.etree.ElementTree as ET
plist, feed, name, size, internal = sys.argv[1:]
with open(plist, 'rb') as f:
    info = plistlib.load(f)
root = ET.parse(feed).getroot()
ns = {'s': 'http://www.andymatuschak.org/xml-namespaces/sparkle'}
item = root.find('./channel/item')
assert item is not None
assert item.findtext('s:version', namespaces=ns) == internal
assert item.findtext('s:shortVersionString', namespaces=ns) == info['CFBundleShortVersionString']
enclosure = item.find('enclosure')
assert enclosure is not None
assert enclosure.get('url') == 'https://updates.swordsmen.ai/macOS/direct/' + name
assert enclosure.get('length') == size
assert enclosure.get('{%s}edSignature' % ns['s'])
print('Local DMG and signed appcast match:', internal, size, 'bytes')
PY

# Check the live feed before publishing. A rerun after uploading only the DMG
# is allowed, while replacing the live feed with an older/equal version is not.
live_feed="$(mktemp)"
trap 'rm -f "$live_feed"' EXIT
status '[3/7] 正在核对线上旧版本…'
if curl --noproxy '*' --fail --silent --show-error --max-time 15 "$public_base/appcast.xml" -o "$live_feed"; then
    python3 - "$live_feed" "$internal" <<'PY'
import sys, xml.etree.ElementTree as ET
ns = {'s': 'http://www.andymatuschak.org/xml-namespaces/sparkle'}
old = ET.parse(sys.argv[1]).findtext('./channel/item/s:version', namespaces=ns)
new = sys.argv[2]
def parts(value):
    return tuple(int(x) for x in value.split('.'))
if old is None or parts(new) <= parts(old):
    raise SystemExit(f'Live Sparkle version {old!r} is not older than {new!r}; refusing publication')
print('Live Sparkle version:', old, '->', new)
PY
else
    print -u2 'Unable to read current public appcast; refusing publication'
    exit 1
fi

direct_rclone() {
    env -u HTTP_PROXY -u HTTPS_PROXY -u ALL_PROXY -u http_proxy -u https_proxy -u all_proxy rclone "$@"
}

# Keep the multi-GB upload off the paid system proxy. Restore each switch to
# its original state even if publishing fails or the user interrupts it.
status '[4/7] 正在检查 Clash TUN 与 Wi-Fi 系统代理…'
clash_config="$HOME/Library/Application Support/io.github.clash-verge-rev.clash-verge-rev/clash-verge.yaml"
if [[ -f "$clash_config" ]]; then
    tun_enabled="$(awk '/^tun:/ { in_tun=1; next } in_tun && /^[^[:space:]]/ { exit } in_tun && /^[[:space:]]+enable:/ { print $2; exit }' "$clash_config")"
    [[ "$tun_enabled" != true ]] || { error_status '代理风险：Clash TUN 模式已开启；请关闭后再运行。'; exit 1; }
fi
wifi_service='Wi-Fi'
web_proxy_state="$(networksetup -getwebproxy "$wifi_service" | awk '/^Enabled:/ {print $2; exit}')"
secure_proxy_state="$(networksetup -getsecurewebproxy "$wifi_service" | awk '/^Enabled:/ {print $2; exit}')"
socks_proxy_state="$(networksetup -getsocksfirewallproxy "$wifi_service" | awk '/^Enabled:/ {print $2; exit}')"
for state in "$web_proxy_state" "$secure_proxy_state" "$socks_proxy_state"; do
    [[ "$state" == Yes || "$state" == No ]] || { print -u2 'Cannot read Wi-Fi proxy state; refusing upload'; exit 1; }
done
restore_wifi_proxy() {
    networksetup -setwebproxystate "$wifi_service" "$([[ "$web_proxy_state" == Yes ]] && print on || print off)" >/dev/null
    networksetup -setsecurewebproxystate "$wifi_service" "$([[ "$secure_proxy_state" == Yes ]] && print on || print off)" >/dev/null
    networksetup -setsocksfirewallproxystate "$wifi_service" "$([[ "$socks_proxy_state" == Yes ]] && print on || print off)" >/dev/null
}
cleanup() {
    if [[ -n "${upload_pid:-}" ]] && kill -0 "$upload_pid" 2>/dev/null; then
        kill "$upload_pid" 2>/dev/null || true
        wait "$upload_pid" 2>/dev/null || true
    fi
    restore_wifi_proxy
    rm -f "$live_feed"
}
trap cleanup EXIT
networksetup -setwebproxystate "$wifi_service" off
networksetup -setsecurewebproxystate "$wifi_service" off
networksetup -setsocksfirewallproxystate "$wifi_service" off
status "${color_green}直连准备就绪：Wi-Fi 系统代理已关闭，Clash TUN 未开启；退出时恢复原代理状态。${color_reset}"

status "[5/7] 正在直连上传 $dmg_name（$new_bytes 字节）；下面显示 rclone 进度…"
env -u HTTP_PROXY -u HTTPS_PROXY -u ALL_PROXY -u http_proxy -u https_proxy -u all_proxy \
    rclone copyto "$dmg" "$remote_dir/$dmg_name" \
    --s3-upload-cutoff 100M --s3-chunk-size 100M --progress &
upload_pid=$!
direct_confirmed=false
for attempt in {1..30}; do
    connections="$(lsof -nP -a -p "$upload_pid" -iTCP -sTCP:ESTABLISHED 2>/dev/null | awk 'NR > 1 {print $NF}' || true)"
    if [[ -n "$connections" ]]; then
        if print -r -- "$connections" | rg -q -- '->(127\.|localhost:|\[::1\]|::1:)'; then
            error_status "检测到上传进程连接本地代理端口：${connections%%$'\n'*}；已停止上传。"
            exit 1
        fi
        endpoint="${connections%%$'\n'*}"
        status "${color_green}直连已确认：rclone $endpoint（没有连接本地代理端口）${color_reset}"
        direct_confirmed=true
        break
    fi
    kill -0 "$upload_pid" 2>/dev/null || break
    sleep 1
done
if [[ "$direct_confirmed" != true ]]; then
    error_status '未能确认 rclone 的直连端点；为避免误走代理，已停止上传。'
    exit 1
fi
wait "$upload_pid"
upload_pid=''

status '[6/7] 上传完成；正在核对 R2 和公网文件大小…'
remote_bytes="$(direct_rclone lsl "$remote_dir/$dmg_name" | awk 'NR==1 {print $1}')"
[[ "$remote_bytes" == "$new_bytes" ]] || {
    print -u2 "R2 size mismatch: local=$new_bytes remote=$remote_bytes"; exit 1
}
head_bytes="$(curl --noproxy '*' --fail --silent --show-error --retry 3 --retry-delay 5 \
    --max-time 20 -I "$public_base/$dmg_name" | awk 'BEGIN{IGNORECASE=1} tolower($1)=="content-length:" {gsub("\r", "", $2); print $2}' | tail -1)"
[[ "$head_bytes" == "$new_bytes" ]] || {
    print -u2 "Public DMG size mismatch: local=$new_bytes public=$head_bytes"; exit 1
}

status '[7/7] DMG 核对通过；正在发布并验证 appcast.xml…'
direct_rclone copyto "$feed" "$remote_dir/appcast.xml"
curl --noproxy '*' --fail --silent --show-error --retry 3 --retry-delay 5 \
    --max-time 20 "$public_base/appcast.xml" -o "$live_feed"
cmp -s "$feed" "$live_feed" || {
    print -u2 'Public appcast does not yet match the local feed; check CDN cache'; exit 1
}
status "${color_green}发布成功：DMG 与 appcast.xml 均已核对。${color_reset}"
print -u2 -r -- "${color_yellow}━━━━━━━━━━ 下一步：更新 Cloudflare 的 latest.dmg 302 目标 URL ━━━━━━━━━━${color_reset}"
print -u2 -r -- "${color_cyan}$public_base/$dmg_name${color_reset}"
print -u2 -r -- "${color_yellow}旧客户端升级验收通过后，再删除 R2 中上一版 DMG。${color_reset}"
print "Published: $public_base/$dmg_name"
print "Feed: $public_base/appcast.xml"
