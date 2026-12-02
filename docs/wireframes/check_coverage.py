#!/usr/bin/env python3
"""Coverage check: requirements (Deve/Pode) -> coverage matrix -> frames in the per-profile drawings.

Usage (from the repository root): python3 docs/wireframes/check_coverage.py
Exit code 0 when every assertion holds, 1 otherwise. Standard library only.
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REQUIREMENTS = ROOT / "docs/requisitos/requisitos-mvp.md"
MATRIX = ROOT / "docs/ux/cobertura-requisitos.md"
DRAWINGS_DIR = ROOT / "docs/wireframes"
EXPECTED_FILES = ("comum", "paciente", "secretario", "clinico", "admin", "super-admin")

FRAME_NAME = re.compile(r"^((?:W|D)-[A-Z]+-\d+[a-z]?(?:-DARK)?) ")
SCREEN_ID = re.compile(r"\b((?:W|D)-[A-Z]+-\d+[a-z]?(?:-DARK)?)\b")
DESKTOP_MIN_WIDTH = 1000
IN_SCOPE = ("Deve", "Pode")
BACKEND_MARK = "sem tela (backend)"

errors = []


def fail(message):
    errors.append(message)


def read_requirements():
    """RF id -> priority for every functional requirement row."""
    rows = {}
    pattern = re.compile(r"^\| (RF-[A-Z]+-\d+) +\|.*\| (Deve|Pode|Poderia|Fora) *\|\s*$")
    for line in REQUIREMENTS.read_text(encoding="utf-8").splitlines():
        match = pattern.match(line)
        if match:
            rows[match.group(1)] = match.group(2)
    return rows


def read_frames():
    """Frame id -> (kind, file) from the Excalidraw frame elements of every drawing; each id must live in one file."""
    frames = {}
    for name in EXPECTED_FILES:
        path = DRAWINGS_DIR / f"{name}.excalidraw"
        if not path.exists():
            fail(f"missing drawing {path.name}")
            continue
        document = json.loads(path.read_text(encoding="utf-8"))
        for element in document["elements"]:
            if element.get("type") != "frame" or element.get("isDeleted"):
                continue
            match = FRAME_NAME.match(element["name"])
            if not match:
                fail(f"{name}: frame name without a screen id: {element['name']!r}")
                continue
            frame_id = match.group(1)
            if frame_id in frames:
                fail(f"duplicate frame id {frame_id} (in {frames[frame_id][1]} and {name})")
            kind = "desktop" if element["width"] >= DESKTOP_MIN_WIDTH else "mobile"
            frames[frame_id] = (kind, name)
    if (DRAWINGS_DIR / "mvp.excalidraw").exists():
        fail("docs/wireframes/mvp.excalidraw must not exist (D-78)")
    return frames


def split_sections(text):
    """Markdown '## title' -> list of table rows (cells already stripped)."""
    sections, current = {}, None
    for line in text.splitlines():
        if line.startswith("## "):
            current = line[3:].strip()
            sections[current] = []
        elif current and line.startswith("|") and not re.match(r"^\|[ \-|]+\|$", line):
            sections[current].append([cell.strip() for cell in line.strip().strip("|").split("|")])
    return sections


def ids_in(cell):
    return SCREEN_ID.findall(cell)


def main():
    requirements = read_requirements()
    in_scope = {rf for rf, priority in requirements.items() if priority in IN_SCOPE}
    frames = read_frames()
    mobile = {f for f, (kind, _) in frames.items() if kind == "mobile"}
    desktop = {f for f, (kind, _) in frames.items() if kind == "desktop"}
    matrix_text = MATRIX.read_text(encoding="utf-8")
    sections = split_sections(matrix_text)

    # 1. every Deve/Pode RF is in the matrix, nothing stale, each row has screens or a backend mark
    rf_rows = {}
    for row in sections.get("Matriz de requisitos (RF Deve e Pode)", []):
        if row[0] == "ID" or len(row) != 6:
            continue
        rf_rows[row[0]] = row
    for rf in sorted(in_scope - set(rf_rows)):
        fail(f"{rf} ({requirements[rf]}) missing from the matrix")
    for rf in sorted(set(rf_rows) - in_scope):
        fail(f"{rf} is in the matrix but is not a Deve/Pode requirement")
    for rf, row in rf_rows.items():
        mobile_ids, desktop_ids = ids_in(row[2]), ids_in(row[3])
        if BACKEND_MARK not in row[2] and not mobile_ids:
            fail(f"{rf} has no mobile screen and is not marked '{BACKEND_MARK}'")
        if BACKEND_MARK in row[2] and not row[5]:
            fail(f"{rf} is backend-only but has no reason in Obs")
        for screen in mobile_ids:
            if screen not in mobile:
                fail(f"{rf}: {screen} is not a mobile frame")
        for screen in desktop_ids:
            if screen not in desktop:
                fail(f"{rf}: {screen} is not a desktop frame")
        if mobile_ids and not desktop_ids:
            fail(f"{rf} cites mobile screens but no desktop screen")
        listed = sorted(x.strip() for x in row[4].split(",") if x.strip() and x.strip() != "-")
        actual = sorted({frames[s][1] for s in mobile_ids + desktop_ids if s in frames})
        if listed != actual:
            fail(f"{rf}: Arquivo column {listed} does not match the files of its screens {actual}")

    # 2. every screen id cited anywhere in the matrix exists as a frame
    cited = set(ids_in(matrix_text))
    for screen in sorted(cited - set(frames)):
        fail(f"{screen} is cited in the matrix but is not a frame in the drawing")

    # 3. every frame is cited at least once
    for screen in sorted(set(frames) - cited):
        fail(f"frame {screen} is never cited in the matrix")

    # 4. every mobile screen has a desktop counterpart listed (dark variants point to their light screen)
    mapping = {}
    for row in sections.get("Mapa mobile para desktop", []):
        if row[0] in ("Mobile",) or len(row) != 4:
            continue
        mapping[row[0]] = row
    for screen in sorted(mobile):
        row = mapping.get(screen)
        if row is None:
            fail(f"mobile screen {screen} missing from the mobile -> desktop map")
            continue
        if screen.endswith("-DARK"):
            continue
        if row[2] != frames[screen][1]:
            fail(f"{screen}: map says file {row[2]!r} but the frame is in {frames[screen][1]!r}")
        counterparts = ids_in(row[3])
        if not counterparts:
            fail(f"mobile screen {screen} has no desktop counterpart")
        for counterpart in counterparts:
            if counterpart not in desktop:
                fail(f"{screen}: counterpart {counterpart} is not a desktop frame")
    for screen in sorted(set(mapping) - mobile):
        fail(f"{screen} is in the map but is not a mobile frame")

    # 5. use cases UC-01..UC-11 all have screens
    uc_rows = {row[0]: row for row in sections.get("Casos de uso", []) if row[0].startswith("UC-")}
    for number in range(1, 12):
        uc = f"UC-{number:02d}"
        row = uc_rows.get(uc)
        if not row or not ids_in(row[2]):
            fail(f"{uc} has no mobile screen in the matrix")

    # 6. dark variants exist (3 or 4) and point to light screens that exist
    dark = sorted(f for f in frames if f.endswith("-DARK"))
    if not 3 <= len(dark) <= 4:
        fail(f"expected 3-4 dark frames, found {len(dark)}")
    for screen in dark:
        if screen[:-5] not in frames:
            fail(f"dark frame {screen} has no light counterpart")

    print(f"requirements in scope (Deve+Pode): {len(in_scope)}; matrix rows: {len(rf_rows)}")
    print(f"frames: {len(mobile)} mobile (incl. {len(dark)} dark), {len(desktop)} desktop; cited ids: {len(cited)}")
    for name in EXPECTED_FILES:
        in_file = [f for f, (_, fl) in frames.items() if fl == name]
        print(f"  {name}.excalidraw: {len([f for f in in_file if f in mobile])} mobile, {len([f for f in in_file if f in desktop])} desktop")
    backend = sorted(rf for rf, row in rf_rows.items() if BACKEND_MARK in row[2])
    print(f"backend-only (no screen): {len(backend)} -> {', '.join(backend)}")
    if errors:
        print(f"\nFAIL: {len(errors)} problem(s)")
        for message in errors:
            print(f"  - {message}")
        return 1
    print("OK: all coverage assertions hold")
    return 0


if __name__ == "__main__":
    sys.exit(main())
