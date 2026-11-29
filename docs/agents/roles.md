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

`GLOSSARY.md` and `docs/adr/` belong to every role. Any role adds a term or an ADR the moment it is resolved. ADRs of every kind share the one numbered sequence.

`GLOSSARY.md` holds **definitions**: what a term means and how it relates to other terms. Rules about how a thing behaves (in play, in the story, in the code) go in the owning role's compartment, and the glossary entry may point there.

## Reading and writing

- **Write** only in your own compartment and the shared layer.
- **Record what the user stated.** A decision goes into a doc only in the form the user gave it. When you infer an answer from another answer (a chosen word implying a fact about the world, say), ask it as a question first, then record the reply. The decisions in a `ready-*` issue count as user-stated: only `/to-spec` and `/to-tickets` open those issues, from the user's grilling ([triage-labels.md](triage-labels.md#who-opens-ready-issues)). English game text in one is the exception: it counts only where the issue marks it as the user's wording ([conventions.md](../developer/conventions.md#translation)).
- **Read** your own compartment by default. Read another compartment when the task crosses into what that role owns.
- **Test for ownership**: a fact belongs to the role that would have to change the doc if the fact were wrong. For a quest, the designer owns objectives, branching and rewards; the writer owns its fiction and words; the developer owns how it is built.
- **Shipped in-game text** lives with the game's data files. The writer compartment holds drafts and reference material.

## Handoffs

Issues are each role's queue: a session finds its work with `gh issue list --label role:<role>`. Anything a later session has to pick up goes there, labelled for the role that owns it (see [triage-labels.md](triage-labels.md)).

Both kinds of issue below are intake issues: label them `needs-triage`, never `ready-for-agent` or `ready-for-human`, and say where they came from (issue or PR). [triage-labels.md](triage-labels.md#who-opens-ready-issues) says why and how they close.

- **Work for another role**: when your work leaves another role something to do (a gap or error in its doc, a decision it owns, follow-up work your change causes), open an issue for it and carry on. If it blocks the current task, tell the user as well. Describe the outcome the owning role must deliver: what the player sees, and when it is done. The owning role decides how it is built and checks how the engine behaves.
- **Your own open questions**: before a session ends with questions still open, open an issue for your own role that lists them.

## When docs disagree

Precedence, highest first:

1. ADRs
2. `GLOSSARY.md`
3. The owning role's compartment

A statement in any other compartment loses; open a handoff issue against the compartment that holds it.

When you change an ADR or a glossary entry, search the compartments for the rules it changed, and open a handoff issue for each one that now disagrees.

## Adding a role

Add a `docs/<role>/README.md` brief, a row in the table above, and a `role:<role>` label.

## Checking the structure

Run `python scripts/check_docs.py` to check these rules locally (index coverage, the role table, ADR numbering, relative links); CI runs it on every pull request.
