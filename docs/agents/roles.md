# Session roles

Every session works as one **session role**, shortened to "role" in this file. It is distinct from the triage skill's "role", which is a triage state (see [triage-labels.md](triage-labels.md)). A role has a **compartment**: a folder under `docs/` that it owns, entered through its `README.md` brief.

| Role      | Compartment       | Owns                                                                   |
| --------- | ----------------- | ---------------------------------------------------------------------- |
| developer | `docs/developer/` | How the game is built: architecture, technical conventions, tooling    |
| designer  | `docs/designer/`  | How the game plays: mechanics, systems, structure, balance, pacing     |
| writer    | `docs/writer/`    | What the game says: premise, world, characters, dialogue, lore         |

## Taking a role

Take the role the user declares. When none is declared, infer it from the task and state which role you took in your first reply.

Then read that role's brief, plus the shared layer as [domain.md](domain.md) describes.

## The shared layer

`GLOSSARY.md` and `docs/adr/` belong to every role. Any role adds a term or an ADR the moment it is resolved. ADRs of every kind (technical, design, narrative) share the one numbered sequence.

## Reading and writing

- **Write** only in your own compartment and the shared layer.
- **Read** your own compartment by default. Read another compartment when the task crosses into what that role owns.
- **Test for ownership**: a fact belongs to the role that would have to change the doc if the fact were wrong. For a quest, the designer owns objectives, branching and rewards; the writer owns its fiction and words; the developer owns how it is built.
- **Shipped in-game text** lives with the game's data files. The writer compartment holds drafts and reference material.

## Handoffs

When another role's doc is missing something or is wrong, open an issue labelled for the owning role (see [triage-labels.md](triage-labels.md)) and carry on. If the gap blocks the current task, tell the user as well.

## When docs disagree

Precedence, highest first:

1. ADRs
2. `GLOSSARY.md`
3. The owning role's compartment

A statement in any other compartment loses; open a handoff issue against the compartment that holds it.

## Adding a role

Add a `docs/<role>/README.md` brief, a row in the table above, and a `role:<role>` label.

## Checking the structure

Run `python scripts/check_docs.py` to check these rules locally (index coverage, the role table, ADR numbering, relative links); CI runs it on every pull request.
