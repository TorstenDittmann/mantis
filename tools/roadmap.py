"""Refresh the roadmap summary and validate the Markdown handoff. Python 3.10+."""
import argparse
import re
import sys
from pathlib import Path
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
START, END = "<!-- progress:start -->", "<!-- progress:end -->"
ITEM = re.compile(r"- \[([ x])\] `([A-Z]+-[0-9]{2,})` (\S.*)")
LINK = re.compile(r"\[[^\]\n]+\]\(([^)]+)\)")
# One file per handoff, so parallel branches add files instead of editing the same lines.
HANDOFF = re.compile(r"[0-9]{4}-[0-9]{2}-[0-9]{2}-[a-z0-9]+(?:-[a-z0-9]+)*\.md")


def prose(markdown):
    # Do not count sample tasks or parse literal link syntax in fenced examples.
    return re.sub(r"^```[^\n]*\n.*?^```[ \t]*$", lambda m: "\n" * m[0].count("\n"), markdown, flags=re.M | re.S)


def validate_links(root, source, contents):
    for link in LINK.findall(prose(contents)):
        target = urlsplit(link)
        if target.scheme in ("http", "https"):
            continue
        path = (source.parent / unquote(target.path)).resolve() if target.path else source
        if not path.is_relative_to(root) or not path.exists():
            raise ValueError(f"{source.relative_to(root)} has a missing target {link}")
        if target.fragment and path.suffix == ".md":
            headings = re.findall(r"^#{1,6} (.+)$", path.read_text(encoding="utf-8"), re.M)
            slugs = {re.sub(r"[^\w -]", "", title.lower()).replace(" ", "-") for title in headings}
            if unquote(target.fragment) not in slugs:
                raise ValueError(f"{source.relative_to(root)} has a missing heading {link}")


def refresh(root, write=False, check=False):
    docs = root / "docs"
    index = docs / "roadmap.md"
    original = index.read_text(encoding="utf-8")
    before, _, rest = original.partition(START)
    _, _, after = rest.partition(END)
    if original.count(START) != 1 or original.count(END) != 1 or END not in rest:
        raise ValueError("Expected one ordered pair of progress markers in docs/roadmap.md")

    files = sorted((docs / "roadmap").glob("*.md"))
    if not files:
        raise ValueError("No checklists found in docs/roadmap")
    table = ["| Area | Verified | Open | First open item |", "| --- | ---: | ---: | --- |"]
    ids = set()
    total = 0
    areas = set()
    for path in files:
        prefix = re.match(r"([0-9]{2})-", path.name)
        if not prefix or int(prefix[1]) in areas:
            raise ValueError(f"{path.name} needs a unique two-digit area number")
        area = int(prefix[1])
        areas.add(area)
        contents = path.read_text(encoding="utf-8")
        title, _, _ = contents.partition("\n")
        if not title.startswith("# ") or not title[2:].strip():
            raise ValueError(f"{path.name} needs a title")
        done, pending = 0, []
        for number, line in enumerate(prose(contents).splitlines(), 1):
            # A list of related links is legal. Also flag an ID whose box was deleted.
            if not re.match(r"\s*[-*+]\s*(?:\[[^\]]?\](?!\()|`?[A-Z]+-[0-9]+)", line):
                continue
            where = f"{path.name}:{number}"
            match = ITEM.fullmatch(line)
            if not match:
                raise ValueError(f"{where} malformed checklist entry")
            state, key, description = match.groups()
            if key in ids:
                raise ValueError(f"{where} duplicate ID {key}")
            ids.add(key)
            if state == "x":
                if not any(urlsplit(link).path for link in LINK.findall(description)):
                    raise ValueError(f"{where} {key} needs an evidence link")
                done += 1
            else:
                pending.append(key)
        if not done and not pending:
            raise ValueError(f"{path.name} has no checklist entries")
        total += done
        next_item = f"`{pending[0]}`" if pending else "—"
        table.append(f"| [{title[2:]}](roadmap/{path.name}) | {done} | {len(pending)} | {next_item} |")
        if area == 6:
            release = (total, len(ids) - total)
            table.append(f"| **Release criteria** | **{release[0]}** | **{release[1]}** | |")
    if not set(range(1, 12)).issubset(areas) or 0 in areas:
        raise ValueError("Expected release areas 01–06 and high-end 3D areas 07–11")
    table.append(f"| **High-end 3D** | **{total - release[0]}** | **{len(ids) - total - release[1]}** | |")
    table.append(f"| **Total** | **{total}** | **{len(ids) - total}** | |")
    updated = before + START + "\n\n" + "\n".join(table) + "\n\n" + END + after
    validate_links(root, index, updated)
    for path in [root / "AGENTS.md", docs / "maintainers.md", docs / "progress.md", *sorted(docs.glob("beta*.md")), *files]:
        validate_links(root, path, path.read_text(encoding="utf-8"))
    for path in sorted((docs / "progress").glob("*")):
        if path.name != "README.md" and not HANDOFF.fullmatch(path.name):
            raise ValueError(f"docs/progress/{path.name} needs a YYYY-MM-DD-topic.md handoff name")
        validate_links(root, path, path.read_text(encoding="utf-8"))
    if original != updated:
        if check:
            raise ValueError("Stale progress table. Run python3 tools/roadmap.py --write")
        if write:
            index.write_text(updated, encoding="utf-8")
    return "\n".join(table)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    flags = parser.add_mutually_exclusive_group()
    flags.add_argument("--check", action="store_true", help="fail on a stale summary")
    flags.add_argument("--write", action="store_true", help="refresh only the summary table")
    args = parser.parse_args()
    try:
        print(refresh(ROOT, args.write, args.check))
    except (OSError, ValueError) as exc:
        sys.exit(str(exc))
