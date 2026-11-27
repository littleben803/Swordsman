#!/usr/bin/env python3
"""Customize English Sparkle update copy in the staged Release framework."""

import plistlib
import sys
from pathlib import Path


def main() -> None:
    framework = Path(sys.argv[1])
    strings = framework / "Versions/B/Resources/Base.lproj/Sparkle.strings"
    with strings.open("rb") as source:
        entries = plistlib.load(source)

    replacements = {
        "%@ %@ is now available—you have %@. Would you like to download it now?":
            "%2$@ is now available — current is %3$@. Would you like to download it now?",
        "%@ %@ is now available—you have %@. This is an important update; would you like to download it now?":
            "%2$@ is now available — current is %3$@. This is an important update; would you like to download it now?",
    }
    for key, value in replacements.items():
        if key not in entries:
            raise ValueError(f"Sparkle localization key missing: {key}")
        entries[key] = value

    with strings.open("wb") as destination:
        plistlib.dump(entries, destination, fmt=plistlib.FMT_BINARY)


if __name__ == "__main__":
    main()
