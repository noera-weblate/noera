## Session roles

Every session works as one session role: `developer`, `designer`, or `writer`. Before starting any task, read `docs/agents/roles.md`, then your session role's brief at `docs/<role>/README.md`.

## Git

Before any git work, run `git fetch --prune`. The user merges PRs and deletes their branches on GitHub, so the local copy goes stale between sessions. When the current branch's upstream is gone after the fetch, start new work on a fresh branch from `origin/main`. A local branch that already has the new branch's name but no commits beyond `origin/main` is left over from an earlier session: reset it to `origin/main` and use it.

Name a branch `<prefix>/<topic>`, where the prefix is your session role (`dev/`, `design/`, `writer/`), or `chore/` for retros and agent setup.

## Agent skills

### Issue tracker

Issues live in GitHub Issues on `sylvia-moonfish/noera`. Read, create or edit one with the commands in `docs/agents/issue-tracker.md`.

### Triage labels

Before labelling a new issue or closing an intake issue after its grilling, read `docs/agents/triage-labels.md`: only `/to-spec` and `/to-tickets` open `ready-*` issues, and every other issue is a `needs-triage` intake issue. It also maps triage states and session roles to label strings.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root, shared by every role. See `docs/agents/domain.md`.
