# Triage Labels

The skills speak in terms of five canonical triage roles. This file maps those roles to the actual label strings used in this repo's issue tracker.

| Label in mattpocock/skills | Label in our tracker | Meaning                                  |
| -------------------------- | -------------------- | ---------------------------------------- |
| `needs-triage`             | `needs-triage`       | Intake issue: the user grills it before any work starts (see [Who opens ready issues](#who-opens-ready-issues)) |
| `needs-info`               | `needs-info`         | Waiting on reporter for more information |
| `ready-for-agent`          | `ready-for-agent`    | Fully specified, ready for an AFK agent  |
| `ready-for-human`          | `ready-for-human`    | At least one step needs a person (an account, a password, a payment, a judgement only the user makes); the body names those steps, and an agent does the rest |
| `wontfix`                  | `wontfix`            | Will not be actioned                     |

When a skill mentions a role (e.g. "apply the AFK-ready triage label"), use the corresponding label string from this table.

Edit the "Label in our tracker" column to match whatever vocabulary you actually use.

## Who opens ready issues

Only `/to-spec` and `/to-tickets` open an issue labelled `ready-for-agent` or `ready-for-human`.

Every other issue an agent opens is an **intake issue**, labelled `needs-triage` plus its session-role label below. That covers handoffs to another role and open questions left at the end of a session, from grilling or from any other work. Its body lists the questions or the outcome wanted, and the issue or PR it came from. It carries no agent brief: the user grills it later, and that grilling writes the spec.

An intake issue never moves to a `ready-*` label itself. After its grilling it closes one of two ways:

- **Work to build**: `/to-spec` or `/to-tickets` opens the ready issues as sub-issues of the intake issue (or linked to it), and the intake issue closes with a comment pointing to them.
- **A decision or a fact**: it closes with a comment naming the doc or commit that records the answer.

A ready issue with sub-issues is a **parent**, such as a spec that `/to-tickets` split. Work its open sub-issues. Once the last one closes, a run on the parent is the **final check**: check every item of the parent's acceptance on current `main`: **Acceptance criteria** in a ticket, **Testing Decisions** and **User Stories** in a spec. Include the manual steps, since later sub-issues can break what an earlier one checked. Where an item promises a check fails, break its input, see the check fail, then restore the input. Then close the parent with a comment pointing to its sub-issues and giving each check's result. A failed check is a new sub-issue, and the parent stays open.

## Session-role labels

Separate from the triage labels above: every issue also carries the label of the session role (developer, designer, writer; see [roles.md](roles.md)) that owns the work. A session lists its queue with `gh issue list --label role:<role>`.

| Label            | Owner       |
| ---------------- | ----------- |
| `role:developer` | developer   |
| `role:designer`  | designer    |
| `role:writer`    | writer      |
