# Weblate

Weblate is where the writer reviews English game text. It runs on the user's PC: Docker in the WSL distro `Ubuntu-24.04`, from the compose folder `~/weblate-docker`, at `http://localhost:8080`. Why it's set up this way is in #16. How translation files work is in [conventions.md](conventions.md#translation) and [ADR-0004](../adr/0004-monolingual-po-with-korean-source.md).

Weblate pulls `main` over public HTTPS and sends changes back as pull requests from the `noera-weblate` bot account's fork. It has no write access to `noera`. The bot's token lives only in the compose override. Weblate uses the token for GitHub's API (the fork and the PR) but pushes to the fork over SSH, so the bot account also holds Weblate's public SSH key (`/app/data/ssh/id_ed25519.pub` in the container). A push that fails with "Permission denied (publickey)" means that key is missing from the bot account.

## Starting and stopping

- **It runs only when started by hand.** Nothing keeps it alive: WSL stops about 3 minutes after its last process exits, and that takes Weblate down.
- **Start** it by opening a WSL terminal on `Ubuntu-24.04` and leaving it open. The containers start on their own with WSL and answer in under a minute. If they don't (after a `docker compose down`, say), run `docker compose up -d` in the compose folder.
- **Stop** it by closing that terminal: WSL, and Weblate with it, stops about 3 minutes later. The data stays in Docker volumes.
- **A developer session asks the user before using Weblate when it isn't running.** It doesn't start WSL or work around Weblate unasked. Check with `wsl -l -v` or by loading `http://localhost:8080`, never with `wsl -d`, which starts the distro.

## Before working: Update

Weblate never pulls on a schedule, and it can't receive GitHub webhooks. Press **Update** on the `noera` project before reviewing, so the review runs against the latest `main`.

**Review from a personal account, not `admin`.** Weblate commits under the account that made the change, so give that account the reviewer's git name and email. Also set its commit email to that address and its commit name to public: by default Weblate commits under a private placeholder address. Add the account to the `noera` project's **VCS** team (role "Manage repository"), or it can't press Update or Commit. `admin` is only for setup.

## After working: Commit

Press **Commit** on the `noera` project at the end of each review session. "Push on commit" is on, so the approvals become a pull request against `main` straight away, instead of waiting for Weblate's 24-hour commit age. While that PR is open, later commits go to the same branch and PR.

**CI on a Weblate PR may wait for approval.** GitHub holds workflows from a first-time contributor's fork until the repo owner presses **Approve and run workflows** on the PR. Approve only after reading the diff.

**Merge a Weblate PR only with a merge commit.** After a squash or rebase, Weblate doesn't recognise the commits on `main` as its own. The repo settings allow only merge commits.

## Adding a component

Each folder with text is one component in the `noera` project, named and slugged after its folder, matching its key prefix: `shared`, `inspection` and so on.

- **A feature's component is created once its first `ko.po` is on `main`**, not before: Weblate reads `main`.
- **Create it with [weblate_component.py](../../scripts/weblate_component.py)** through Weblate's shell. In WSL, from the compose folder, with the script read from the repo checkout:

  ```sh
  docker compose exec -T -e WEBLATE_ACTION=create -e WEBLATE_FOLDER=<folder> weblate weblate shell < <checkout>/scripts/weblate_component.py
  ```

  The script holds the component settings. The `shared` component owns the repository. Every other component links to it through `weblate://noera/shared`, so all components share one checkout.
- **Check it after creating it**, once Weblate has loaded it, by running the same command with `WEBLATE_ACTION=check` and no folder. It reads back every component against those settings, including that Korean is read-only and that English entries that aren't fuzzy are Translated. Its last line is `CHECK PASSED` or `CHECK FAILED`; the shell's exit code doesn't reflect it. Put the output in the PR.

## Scripting Weblate

- **Weblate's behaviour and setting names are read in the installed source**, at `/app/venv/lib/python3.*/site-packages/weblate` in the `weblate` container, never recalled from memory or the online docs. Before work on an issue that names a Weblate setting or add-on, check that it exists there; settings move between versions.
- **Pipe scripts in over stdin**: Python into `docker compose exec -T weblate weblate shell`, shell commands into `docker compose exec -T weblate bash`. Nested `bash -c` quoting through `wsl` and `docker` breaks.

## Backups

There are none yet. Translations reach git through the pull requests Weblate opens, so little is lost with the install. Turn on Weblate's daily backups once uncommitted work or accounts become worth keeping.

## Hosted Weblate

Move to paid Hosted Weblate once someone else needs access or the key count grows. The repo has no licence, so the free hosted plan doesn't apply.
