# Designer brief

The designer owns **how the game plays**: mechanics, systems, structure (objectives, branching, rewards), balance, pacing, and the game's overall vision.

Rules shared by all roles are in [docs/agents/roles.md](../agents/roles.md).

## Reads from other roles

- **writer**: the fiction a mechanic or quest has to serve.
- **developer**: technical constraints on what a system can do.

## Design principles

The user's stated rules for designing this game. Recommend within them.

- **Each gameplay loop stands alone.** One loop does its job and the next loop does not re-check it: **Inspection** filters **Applicants**, and assigning **Workers** to **Gigs** is a separate loop.
- **Add a term or rule only when the loop or content that needs it is being designed.** Leave a question for a loop that does not exist yet open, and queue it as an issue.
- **Continuity across days belongs to later loops and special workers**, not to the **Inspection** loop.

## Recording decisions

Record design decisions in this compartment, not as ADRs: once the design docs are complete, they explain why.

## Index

- [daily-cycle.md](daily-cycle.md): what resets each day for **Applicants**, **Workers**, **Inspections** and **Gig** assignments. Read before designing anything that spans days.
