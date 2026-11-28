"""Create the Weblate component for one text folder (docs/developer/weblate.md).

Runs inside Weblate's Django shell, not on its own. In WSL, from the Weblate
compose folder, with the folder name as WEBLATE_FOLDER:

  docker compose exec -T -e WEBLATE_FOLDER=<folder> weblate weblate shell \
      < <checkout>/scripts/weblate_component.py

<folder> is `shared` or a feature name; the component is named and slugged
after it. The `shared` component owns the repository (read over public HTTPS)
and must exist first; every other component links to it.
"""

import os

from weblate.lang.models import Language
from weblate.trans.models import Component, Project

PROJECT = "noera"
REPO = "https://github.com/sylvia-moonfish/noera.git"
REPO_OWNER_COMPONENT = "shared"

folder = os.environ["WEBLATE_FOLDER"]
if folder == REPO_OWNER_COMPONENT:
    path, repo = "shared", REPO
else:
    if not Component.objects.filter(
        project__slug=PROJECT, slug=REPO_OWNER_COMPONENT
    ).exists():
        raise SystemExit(f"Create {PROJECT}/{REPO_OWNER_COMPONENT} first")
    path, repo = f"features/{folder}", f"weblate://{PROJECT}/{REPO_OWNER_COMPONENT}"

project, _ = Project.objects.get_or_create(slug=PROJECT, defaults={"name": PROJECT})
if Component.objects.filter(project=project, slug=folder).exists():
    raise SystemExit(f"Component {PROJECT}/{folder} already exists")

Component.objects.create(
    project=project,
    name=folder,
    slug=folder,
    vcs="git",
    repo=repo,
    push="",
    branch="main",
    filemask=f"{path}/content/*.po",
    template=f"{path}/content/ko.po",
    file_format="po-mono",
    source_language=Language.objects.get(code="ko"),
    edit_template=False,
    merge_style="rebase",
    # Weblate's "no line wrapping"; it replaced the gettext customize add-on.
    file_format_params={"po_line_wrap": -1},
)
print(f"Created {PROJECT}/{folder}; Weblate loads its translations in the background")
