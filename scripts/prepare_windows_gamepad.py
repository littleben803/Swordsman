#!/usr/bin/env python3
"""Prepare the isolated Windows build copy's legacy Unity input axes."""
import argparse
from pathlib import Path


def windows_settings(source):
    separator = "  - serializedVersion: 3\n"
    axes, footer = source.split("  m_UsePhysicalKeys:", 1)
    header, *rows = axes.split(separator)

    def row_index(name, field, value):
        matches = [i for i, row in enumerate(rows)
                   if f"    m_Name: {name}\n" in row and f"    {field}: {value}\n" in row]
        if len(matches) != 1:
            raise ValueError(f"Expected one {name} axis with {field}={value}")
        return matches[0]

    for name, old, new in [("Submit", 1, 0), ("Cancel", 0, 1)]:
        i = row_index(name, "altPositiveButton", f"joystick button {old}")
        rows[i] = rows[i].replace(f"joystick button {old}\n", f"joystick button {new}\n")

    # Retain keyboard Info, and free Y for paging. Add face buttons alongside LB/RB.
    del rows[row_index("Info", "positiveButton", "joystick button 3")]
    for name, key, shoulder, face in [("PageUp", "q", 4, 2), ("PageDown", "e", 5, 3)]:
        i = row_index(name, "altPositiveButton", f"joystick button {shoulder}")
        row = rows[i]
        if f"    positiveButton: {key}\n" not in row:
            raise ValueError(f"Unexpected keyboard binding for {name}")
        row = row.replace(f"    positiveButton: {key}\n", f"    positiveButton: joystick button {face}\n")
        rows.append(row.replace(f"    altPositiveButton: joystick button {shoulder}\n", "    altPositiveButton:\n"))

    # Input.GetAxis chooses the strongest same-name binding. The Windows XInput
    # hat uses legacy axes 6/7 (zero-based 5/6), and positive Y already means up.
    for name, stick, hat in [("Horizontal", 0, 5), ("Vertical", 1, 6)]:
        row = rows[row_index(name, "type", "2")]
        if f"    axis: {stick}\n" not in row:
            raise ValueError(f"Unexpected left stick binding for {name}")
        rows.append(row.replace(f"    axis: {stick}\n", f"    axis: {hat}\n").replace("    invert: 1\n", "    invert: 0\n"))
    return header + "".join(separator + row for row in rows) + "  m_UsePhysicalKeys:" + footer


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project_copy", type=Path)
    args = parser.parse_args()
    asset = Path("ProjectSettings/InputManager.asset")
    source = Path(__file__).resolve().parents[1] / asset
    dest = args.project_copy / asset
    if dest.samefile(source):
        parser.error("Specify a separate Windows build copy.")
    original = source.read_text()
    result = windows_settings(original)
    if dest.read_text() == result:
        return
    if dest.read_text() != original:
        parser.error("Input settings in the copy differ from the source project.")
    dest.write_text(result)


if __name__ == "__main__":
    main()
