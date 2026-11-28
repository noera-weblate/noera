"""Create or check the Weblate components for the game's text folders.

See docs/developer/weblate.md. Runs inside Weblate's Django shell, not on its
own. In WSL, from the Weblate compose folder:

  docker compose exec -T -e WEBLATE_ACTION=create -e WEBLATE_FOLDER=<folder> \
      weblate weblate shell < <checkout>/scripts/weblate_component.py
  docker compose exec -T -e WEBLATE_ACTION=check \
      weblate weblate shell < <checkout>/scripts/weblate_component.py

create: makes the component for <folder> (`shared` or a feature name), named
and slugged after it. The `shared` component owns the repository and must
exist first; every other component links to it.

check: reads back every component in the project and prints one line per
problem, then "CHECK PASSED" or "CHECK FAILED". The shell's exit code doesn't
reflect it, so read the last line.
"""

import os
import subprocess

from translate.storage.pypo import pofile
from weblate.lang.models import Language
from weblate.trans.models import Component, Project
from weblate.utils.state import STATE_TRANSLATED
from weblate.vcs.params import CreateMergeRequest

PROJECT = "noera"
REPO = "https://github.com/sylvia-moonfish/noera.git"
REPO_OWNER_COMPONENT = "shared"
LANGUAGES = {"ko", "en"}


def settings(folder: str) -> dict:
    """The component settings for one text folder; create and check share them."""
    if folder == REPO_OWNER_COMPONENT:
        path = "shared"
        # Pushes to the noera-weblate fork and opens a PR against main
        # (create_merge_request, on by default; see problems()). Linked
        # components use these through the owner.
        repository = {"vcs": "github", "repo": REPO, "push_on_commit": True}
    else:
        path = f"features/{folder}"
        repository = {
            "vcs": "git",
            "repo": f"weblate://{PROJECT}/{REPO_OWNER_COMPONENT}",
        }
    return {
        "name": folder,
        "slug": folder,
        **repository,
        "push": "",
        "branch": "main",
        "filemask": f"{path}/content/*.po",
        "template": f"{path}/content/ko.po",
        "file_format": "po-mono",
        "edit_template": False,
        "merge_style": "rebase",
        # Weblate's "no line wrapping"; it replaced the gettext customize add-on.
        "file_format_params": {"po_line_wrap": -1},
    }


def create(folder: str) -> None:
    if folder != REPO_OWNER_COMPONENT and not Component.objects.filter(
        project__slug=PROJECT, slug=REPO_OWNER_COMPONENT
    ).exists():
        raise SystemExit(f"Create {PROJECT}/{REPO_OWNER_COMPONENT} first")
    project, _ = Project.objects.get_or_create(
        slug=PROJECT, defaults={"name": PROJECT}
    )
    if Component.objects.filter(project=project, slug=folder).exists():
        raise SystemExit(f"Component {PROJECT}/{folder} already exists")
    Component.objects.create(
        project=project,
        source_language=Language.objects.get(code="ko"),
        **settings(folder),
    )
    print(f"Created {PROJECT}/{folder}; Weblate loads its translations in the background")


def problems(component: Component) -> list[str]:
    found = []
    for field, want in settings(component.slug).items():
        have = getattr(component, field)
        if have != want:
            found.append(f"{field} is {have!r}, expected {want!r}")
    if component.slug == REPO_OWNER_COMPONENT and not CreateMergeRequest.get_value(
        component.vcs_params
    ):
        found.append("pushes straight to main instead of opening a pull request")
    if component.source_language.code != "ko":
        found.append(f"source language is {component.source_language.code}")

    translations = {t.language.code: t for t in component.translation_set.all()}
    if set(translations) != LANGUAGES:
        found.append(f"languages are {sorted(translations)}, expected {sorted(LANGUAGES)}")
    if "ko" in translations and not all(
        u.readonly for u in translations["ko"].unit_set.all()
    ):
        found.append("Korean can be edited")

    # Every English entry the repo has as non-fuzzy and non-empty must show
    # as Translated; fuzzy and empty ones wait for the writer.
    if "en" in translations:
        en = translations["en"]
        states = {u.context: u.state for u in en.unit_set.all()}
        for entry in pofile.parsefile(en.get_filename()).units:
            key = entry.getid()
            if key and entry.target and not entry.isfuzzy():
                if states.get(key, 0) < STATE_TRANSLATED:
                    found.append(f"en {key} is not Translated")

    dirty = subprocess.run(
        ["git", "status", "--porcelain"],
        cwd=component.full_path,
        capture_output=True,
        text=True,
        check=True,
    ).stdout.strip()
    if dirty:
        found.append(f"checkout has local changes:\n{dirty}")
    return found


def check() -> None:
    components = Component.objects.filter(project__slug=PROJECT).exclude(
        is_glossary=True
    )
    failed = not components.exists()
    if failed:
        print(f"No components in {PROJECT}")
    for component in components:
        alerts = sorted(component.alert_set.values_list("name", flat=True))
        print(f"{component.slug}: alerts {alerts}")
        for problem in problems(component):
            failed = True
            print(f"{component.slug}: {problem}")
    print("CHECK FAILED" if failed else "CHECK PASSED")


action = os.environ["WEBLATE_ACTION"]
if action == "create":
    create(os.environ["WEBLATE_FOLDER"])
elif action == "check":
    check()
else:
    raise SystemExit(f"Unknown WEBLATE_ACTION {action!r}: use create or check")
