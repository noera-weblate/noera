# Weblate

Weblate is where the writer reviews English game text. It runs on the user's PC: Docker in the WSL distro `Ubuntu-24.04`, from the compose folder `~/weblate-docker`, at `http://localhost:8080`. Why it's set up this way is in #16. How translation files work is in [conventions.md](conventions.md#translation) and [ADR-0004](../adr/0004-monolingual-po-with-korean-source.md).

Weblate only reads the repo for now: it pulls `main` over public HTTPS and has no GitHub credentials.

## Starting and stopping

- **It runs only when started by hand.** Nothing keeps it alive: WSL stops about 3 minutes after its last process exits, and that takes Weblate down.
- **Start** it by opening a WSL terminal on `Ubuntu-24.04` and leaving it open. The containers start on their own with WSL and answer in under a minute. If they don't (after a `docker compose down`, say), run `docker compose up -d` in the compose folder.
- **Stop** it by closing that terminal: WSL, and Weblate with it, stops about 3 minutes later. The data stays in Docker volumes.
- **A developer session asks the user before using Weblate when it isn't running.** It doesn't start WSL or work around Weblate unasked. Check with `wsl -l -v` or by loading `http://localhost:8080`, never with `wsl -d`, which starts the distro.

## Before working: Update

Weblate never pulls on a schedule, and it can't receive GitHub webhooks. Press **Update** on the `noera` project before reviewing, so the review runs against the latest `main`.

## Adding a component

Each folder with text is one component in the `noera` project, named and slugged after its folder, matching its key prefix: `shared`, `inspection` and so on.

- **The developer session that adds a feature's first `ko.po` creates its component** in the same session, once that `ko.po` is on `main` (Weblate reads `main`).
- **Create it with [weblate_component.py](../../scripts/weblate_component.py)** through Weblate's shell. In WSL, from the compose folder, with the script read from the repo checkout:

  ```sh
  docker compose exec -T -e WEBLATE_FOLDER=<folder> weblate weblate shell < <checkout>/scripts/weblate_component.py
  ```

  The script holds the component settings. The `shared` component owns the repository. Every other component links to it through `weblate://noera/shared`, so all components share one checkout.
- **Check it after creating it**: Weblate shows Korean read-only and English as the only translation, and the folder's English entries that aren't fuzzy are Translated.

## Backups

There are none yet. Translations reach git through the pull requests Weblate opens (being set up under #16), so little is lost with the install. Turn on Weblate's daily backups once uncommitted work or accounts become worth keeping.

## Hosted Weblate

Move to paid Hosted Weblate once someone else needs access or the key count grows. The repo has no licence, so the free hosted plan doesn't apply.
