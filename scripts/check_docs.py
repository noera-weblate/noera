#!/usr/bin/env python3
"""Check the docs structure rules in docs/agents/roles.md.

Run from anywhere:  python scripts/check_docs.py
Standard library only. Exits 1 and prints one line per violation.

Rules:
  index  every Markdown doc in a session-role compartment is linked from the
         "## Index" section of that compartment's README.md
  roles  every role in the roles.md table has a brief and a role:<role> label
         row, and every compartment folder has a row in the table
  adr    docs/adr/ holds only NNNN-slug.md files, numbered 0001.. with no
         gaps or duplicates
  links  every relative Markdown link in AGENTS.md and docs/ resolves, and a
         #fragment on a link to a Markdown file names one of its headings
"""

import os
import re
import sys
from pathlib import Path, PurePosixPath
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "docs"
ROLES_MD = "docs/agents/roles.md"
LABELS_MD = "docs/agents/triage-labels.md"
NOT_COMPARTMENTS = {"agents", "adr"}  # shared folders under docs/

FENCE = re.compile(r"^[ \t]*(```|~~~).*?^[ \t]*\1[ \t]*$", re.M | re.S)
INLINE_CODE = re.compile(r"`[^`\n]*`")
INLINE_LINK = re.compile(r"\[[^\]]*\]\(\s*(<[^>]*>|[^)\s]+)(?:\s+[\"'][^)]*)?\)")
REF_LINK = re.compile(r"^[ \t]*\[(?!\^)[^\]]+\]:[ \t]*(\S+)", re.M)
SCHEME = re.compile(r"^[a-zA-Z][a-zA-Z0-9+.-]*:")
ADR_NAME = re.compile(r"^(\d{4})-[a-z0-9]+(?:-[a-z0-9]+)*\.md$")
ROLE_NAME = re.compile(r"^[a-z][a-z0-9-]*$")
HEADING = re.compile(r"^[ \t]{0,3}#{1,6}[ \t]+(.*?)(?:[ \t]+#+)?[ \t]*$", re.M)

violations = []


def fail(rule, path, message):
    violations.append((rule, path, message))


def read(rel):
    return (ROOT / rel).read_text(encoding="utf-8")


def exists_exact(rel):
    """True if the repo-relative path exists with exactly this casing.

    Windows and macOS match file names case-insensitively; the Linux runner
    does not, so compare against the real directory listings.
    """
    here = ROOT
    for part in PurePosixPath(rel).parts:
        try:
            if part not in os.listdir(here):
                return False
        except OSError:
            return False
        here = here / part
    return True


def link_targets(text):
    """Link destinations in Markdown text, ignoring code blocks and spans."""
    text = INLINE_CODE.sub("", FENCE.sub("", text))
    found = INLINE_LINK.findall(text) + REF_LINK.findall(text)
    return [t.strip("<>") for t in found]


def resolve(source_rel, target):
    """Repo-relative path a link points at; None if external or anchor-only.

    Returns "" for a link that climbs out of the repo.
    """
    if SCHEME.match(target) or target.startswith("//"):
        return None
    path = unquote(target.split("#", 1)[0].split("?", 1)[0])
    if not path:
        return None
    if path.startswith("/"):
        joined = path.lstrip("/")
    else:
        joined = os.path.join(os.path.dirname(source_rel), path)
    normal = os.path.normpath(joined).replace("\\", "/")
    if normal == ".." or normal.startswith("../"):
        return ""
    return normal


def fragment(target):
    """The #fragment of a link, decoded; "" when it has none."""
    if "#" not in target:
        return ""
    return unquote(target.split("#", 1)[1])


def anchors(rel):
    """The anchors GitHub generates for the headings of a Markdown file.

    GitHub lowercases the heading's text, drops punctuation other than
    hyphens and underscores, turns spaces into hyphens, and suffixes repeats
    with -1, -2 and so on.
    """
    found, seen = set(), {}
    for heading in HEADING.findall(FENCE.sub("", read(rel))):
        text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", heading)  # link text only
        text = re.sub(r"[`*]", "", text)
        slug = re.sub(r"[^\w\- ]", "", text.strip().lower()).replace(" ", "-")
        count = seen.get(slug, 0)
        seen[slug] = count + 1
        found.add(slug if count == 0 else f"{slug}-{count}")
    return found


def table_rows(text):
    """Cells of each Markdown table row, skipping |---| separator rows."""
    rows = []
    for line in FENCE.sub("", text).splitlines():
        line = line.strip()
        if line.startswith("|"):
            cells = [c.strip() for c in line.strip("|").split("|")]
            if not all(re.fullmatch(r":?-+:?", c) for c in cells):
                rows.append(cells)
    return rows


def roles_from_table():
    """Role names from the first column of the table headed "Role"."""
    if not exists_exact(ROLES_MD):
        fail("roles", ROLES_MD, "file is missing, so the role table cannot be read")
        return []
    roles, in_table = [], False
    for line in read(ROLES_MD).splitlines():
        if not line.strip().startswith("|"):
            if in_table:
                break
            continue
        cells = table_rows(line)
        if not cells:
            continue
        cells = cells[0]
        if not in_table:
            in_table = cells[0].lower() == "role"
            continue
        role = cells[0].strip("`")
        if not ROLE_NAME.match(role):
            fail("roles", ROLES_MD, f"role name '{cells[0]}' in the table is not a lowercase folder name")
            continue
        if role in roles:
            fail("roles", ROLES_MD, f"role '{role}' has more than one row in the table")
            continue
        roles.append(role)
        expected = f"docs/{role}/"
        if len(cells) > 1 and cells[1].strip("`") != expected:
            fail("roles", ROLES_MD, f"role '{role}' lists compartment {cells[1]}, expected `{expected}`")
    if not roles:
        fail("roles", ROLES_MD, "found no role rows in a table headed 'Role'")
    return roles


def compartment_dirs():
    if not DOCS.is_dir():
        return []
    return sorted(
        p.name for p in DOCS.iterdir() if p.is_dir() and p.name not in NOT_COMPARTMENTS
    )


def check_roles(roles):
    labels = set()
    if exists_exact(LABELS_MD):
        for cells in table_rows(read(LABELS_MD)):
            labels.update(re.findall(r"`(role:[^`]+)`", cells[0]))
    else:
        fail("roles", LABELS_MD, "file is missing, so role labels cannot be checked")

    for role in roles:
        if not exists_exact(f"docs/{role}/README.md"):
            fail("roles", f"docs/{role}/README.md", f"role '{role}' is in the {ROLES_MD} table but has no brief")
        if exists_exact(LABELS_MD) and f"role:{role}" not in labels:
            fail("roles", LABELS_MD, f"no `role:{role}` row for role '{role}' from the {ROLES_MD} table")

    for name in compartment_dirs():
        if name not in roles:
            fail("roles", f"docs/{name}/", f"folder has no row in the {ROLES_MD} table (only agents/ and adr/ are shared)")
    for label in sorted(labels):
        if label.split(":", 1)[1] not in roles:
            fail("roles", LABELS_MD, f"`{label}` row has no matching role in the {ROLES_MD} table")


def check_index(roles):
    for name in sorted(set(roles) | set(compartment_dirs())):
        folder = DOCS / name
        if not folder.is_dir():
            continue
        docs = sorted(
            p.relative_to(ROOT).as_posix()
            for p in folder.rglob("*.md")
            if p != folder / "README.md"
        )
        readme = f"docs/{name}/README.md"
        if not exists_exact(readme):
            if name not in roles:  # for a role, check_roles reports the missing brief
                fail("index", readme, "compartment has no README.md brief")
            continue
        section = re.search(r"^##[ \t]+Index[ \t]*$(.*?)(?=^#{1,2}[ \t]|\Z)", read(readme), re.M | re.S)
        if not section:
            fail("index", readme, "brief has no '## Index' section")
            continue
        linked = {resolve(readme, t) for t in link_targets(section.group(1))}
        for doc in docs:
            if doc not in linked:
                fail("index", doc, f"not linked from the '## Index' section of {readme}")


def check_adrs():
    folder = DOCS / "adr"
    if not folder.is_dir():
        return
    by_number = {}
    for entry in sorted(p.name for p in folder.iterdir()):
        match = ADR_NAME.match(entry)
        if not match or not (folder / entry).is_file():
            fail("adr", f"docs/adr/{entry}", "name is not NNNN-slug.md (four digits, then lowercase words joined by hyphens)")
            continue
        by_number.setdefault(int(match.group(1)), []).append(entry)
    for number, names in sorted(by_number.items()):
        if number == 0:
            fail("adr", f"docs/adr/{names[0]}", "ADR numbers start at 0001")
        for name in names[1:]:
            fail("adr", f"docs/adr/{name}", f"duplicate ADR number {number:04d} (also {names[0]})")
    if by_number:
        for number in range(1, max(by_number)):
            if number not in by_number:
                fail("adr", "docs/adr/", f"gap in ADR numbering: {number:04d} is missing")


def check_links():
    files = ["AGENTS.md"] if exists_exact("AGENTS.md") else []
    if DOCS.is_dir():
        files += sorted(p.relative_to(ROOT).as_posix() for p in DOCS.rglob("*.md"))
    for rel in files:
        for target in link_targets(read(rel)):
            if target.startswith("#"):
                resolved = rel  # a heading in this same file
            else:
                resolved = resolve(rel, target)
            if resolved is None:
                continue
            if resolved == "":
                fail("links", rel, f"link '{target}' points outside the repo")
            elif not exists_exact(resolved):
                fail("links", rel, f"broken link '{target}' ({resolved} does not exist; names are case-sensitive)")
            elif resolved.endswith(".md") and fragment(target) and fragment(target) not in anchors(resolved):
                fail("links", rel, f"broken link '{target}' ({resolved} has no heading with anchor #{fragment(target)})")


def main():
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8", errors="replace")
    roles = roles_from_table()
    check_roles(roles)
    check_index(roles)
    check_adrs()
    check_links()

    if not violations:
        print(f"docs check passed (roles: {', '.join(roles)})")
        return 0
    annotate = os.environ.get("GITHUB_ACTIONS") == "true"
    for rule, path, message in violations:
        print(f"[{rule}] {path}: {message}")
        if annotate:
            print(f"::error file={path.rstrip('/')},title=docs check ({rule})::{message}")
    print(f"\ndocs check failed: {len(violations)} violation(s)")
    return 1


if __name__ == "__main__":
    sys.exit(main())
