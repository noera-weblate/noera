# Triage Labels

The skills speak in terms of five canonical triage roles. This file maps those roles to the actual label strings used in this repo's issue tracker.

| Label in mattpocock/skills | Label in our tracker | Meaning                                  |
| -------------------------- | -------------------- | ---------------------------------------- |
| `needs-triage`             | `needs-triage`       | Maintainer needs to evaluate this issue  |
| `needs-info`               | `needs-info`         | Waiting on reporter for more information |
| `ready-for-agent`          | `ready-for-agent`    | Fully specified, ready for an AFK agent  |
| `ready-for-human`          | `ready-for-human`    | At least one step needs a person (an account, a password, a payment, a judgement only the user makes); the body names those steps, and an agent does the rest |
| `wontfix`                  | `wontfix`            | Will not be actioned                     |

When a skill mentions a role (e.g. "apply the AFK-ready triage label"), use the corresponding label string from this table.

Edit the "Label in our tracker" column to match whatever vocabulary you actually use.

## Session-role labels

Separate from the triage labels above: every issue also carries the label of the session role (developer, designer, writer; see [roles.md](roles.md)) that owns the work. A session lists its queue with `gh issue list --label role:<role>`.

| Label            | Owner       |
| ---------------- | ----------- |
| `role:developer` | developer   |
| `role:designer`  | designer    |
| `role:writer`    | writer      |
