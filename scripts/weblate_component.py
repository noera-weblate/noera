"""Create the Weblate component for one text folder (docs/developer/weblate.md).

Runs inside Weblate's Django shell, not on its own. From the Weblate compose
folder in WSL, with the folder name as WEBLATE_FOLDER:

  docker compose exec -T -e WEBLATE_FOLDER=<folder> weblate weblate shell \
      < scripts/weblate_component.py

<folder> is `shared` or a feature name; the component is named and slugged
after it. The `shared` component owns the repository (read over public HTTPS)
and creates the `noera` project; every other component links to it.
"""

import os

from weblate.lang.models import Language
from weblate.trans.models import Component, Project

REPO = "https://github.com/sylvia-moonfish/noera.git"
OWNER = "shared"

folder = os.environ["WEBLATE_FOLDER"]
# The shared folder sits at the repo root; features under features/.
path = "shared" if folder == OWNER else f"features/{folder}"

project, _ = Project.objects.get_or_create(slug="noera", defaults={"name": "noera"})
if Component.objects.filter(project=project, slug=folder).exists():
    raise SystemExit(f"Component noera/{folder} already exists")

Component.objects.create(
    project=project,
    name=folder,
    slug=folder,
    vcs="git",
    repo=REPO if folder == OWNER else f"weblate://noera/{OWNER}",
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
print(f"Created noera/{folder}; Weblate loads its translations in the background")
