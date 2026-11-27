#!/usr/bin/env python3
"""Create the signed Sparkle feed for one notarized direct macOS DMG."""

import argparse
from datetime import datetime, timezone
from email.utils import format_datetime
import os
import plistlib
import re
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path


BASE_URL = "https://updates.swordsmen.ai/macOS/direct/"
ACCOUNT = "com.ideaboxapps.swordsman"
SPARKLE_NS = "http://www.andymatuschak.org/xml-namespaces/sparkle"
ET.register_namespace("sparkle", SPARKLE_NS)


def main() -> None:
    root = Path(__file__).resolve().parent.parent
    app = root / "Builds/macOS/Release/Swordsman-Heavens-Fall.app"
    tool = root / "Builds/Tools/Sparkle/2.10.1/bin/sign_update"
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dmg", type=Path, help="Final notarized DMG")
    args = parser.parse_args()
    dmg = args.dmg.resolve(strict=True)
    match = re.fullmatch(
        r"Swordsman-Heavens-Fall_macOS_direct_v([0-9]+\.[0-9]+\.[0-9]+)_b([1-9][0-9]*)_universal\.dmg",
        dmg.name,
    )
    if not match or dmg.parent != app.parent:
        parser.error("DMG must be the canonical macOS direct release in Builds/macOS/Release")
    with (app / "Contents/Info.plist").open("rb") as source:
        info = plistlib.load(source)
    if (
        info.get("CFBundleIdentifier") != "com.ideaboxapps.swordsman"
        or info.get("CFBundleShortVersionString") != match.group(1)
        or str(info.get("SwordsmanDisplayBuild")) != match.group(2)
        or not re.fullmatch(r"[1-9][0-9]*\.[0-9]+\.[1-9][0-9]*", str(info.get("CFBundleVersion")))
        or info.get("SUFeedURL") != BASE_URL + "appcast.xml"
        or not info.get("SUPublicEDKey")
        or not (app / "Contents/Frameworks/Sparkle.framework").is_dir()
    ):
        parser.error("DMG and current updater-enabled Release app do not match")
    if not tool.is_file():
        parser.error("Sparkle signing tool is missing; run scripts/prepare_macos_sparkle.sh")
    subprocess.run(["spctl", "--assess", "--type", "open", "--context",
                    "context:primary-signature", str(dmg)], check=True,
                   stdout=subprocess.DEVNULL)
    signature = subprocess.check_output([str(tool), "--account", ACCOUNT, "-p", str(dmg)], text=True).strip()
    if not re.fullmatch(r"[A-Za-z0-9+/]{86}==", signature):
        raise ValueError("Unexpected Sparkle EdDSA signature format")
    subprocess.run([str(tool), "--account", ACCOUNT, "--verify", str(dmg), signature],
                   check=True, stdout=subprocess.DEVNULL)

    rss = ET.Element("rss", {"version": "2.0"})
    channel = ET.SubElement(rss, "channel")
    ET.SubElement(channel, "title").text = "Swordsman: Heaven’s Fall macOS direct"
    item = ET.SubElement(channel, "item")
    ET.SubElement(item, "title").text = f"Swordsman: Heaven’s Fall {match.group(1)} ({match.group(2)})"
    ET.SubElement(item, f"{{{SPARKLE_NS}}}version").text = str(info["CFBundleVersion"])
    ET.SubElement(item, f"{{{SPARKLE_NS}}}shortVersionString").text = match.group(1)
    ET.SubElement(item, f"{{{SPARKLE_NS}}}minimumSystemVersion").text = "12.0.0"
    ET.SubElement(item, "pubDate").text = format_datetime(datetime.now(timezone.utc), usegmt=True)
    ET.SubElement(item, "enclosure", {
        "url": BASE_URL + dmg.name,
        "length": str(dmg.stat().st_size),
        "type": "application/octet-stream",
        f"{{{SPARKLE_NS}}}edSignature": signature,
    })
    output = dmg.parent / "appcast.xml"
    temporary = output.with_suffix(".xml.tmp")
    ET.ElementTree(rss).write(temporary, encoding="utf-8", xml_declaration=True)
    os.replace(temporary, output)
    print(f"Created {output} for {dmg.name} ({dmg.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
