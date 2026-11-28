## Session roles

Every session works as one session role: `developer`, `designer`, or `writer`. Before starting any task, read `docs/agents/roles.md`, then your session role's brief at `docs/<role>/README.md`.

## Agent skills

### Issue tracker

Issues live in GitHub Issues on `sylvia-moonfish/game3` (via the `gh` CLI). See `docs/agents/issue-tracker.md`.

### Triage labels

Default vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. Session-role labels: `role:developer`, `role:designer`, `role:writer`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root, shared by every role. See `docs/agents/domain.md`.
