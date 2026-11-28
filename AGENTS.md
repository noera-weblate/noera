## Session roles

Every session works as one session role: `developer`, `designer`, or `writer`. Before starting any task, read `docs/agents/roles.md`, then your session role's brief at `docs/<role>/README.md`.

## Git

Before any git work, run `git fetch --prune`. The user merges PRs and deletes their branches on GitHub, so the local copy goes stale between sessions.

## Agent skills

### Issue tracker

Issues live in GitHub Issues on `sylvia-moonfish/noera` (via the `gh` CLI). See `docs/agents/issue-tracker.md`.

### Triage labels

Label strings for triage states and session roles: see `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root, shared by every role. See `docs/agents/domain.md`.
