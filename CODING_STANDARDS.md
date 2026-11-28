# Coding standards

Rules for reviewing a change. Each one needs judgement; structure that a script can check is in `scripts/check_docs.py`, which CI runs.

## Docs

- **A changed rule carries its consequences.** When a change adds or alters a rule in an ADR, `GLOSSARY.md` or a compartment doc, every statement elsewhere that the rule affects is updated in the same change: the owning compartment, the ADRs, `GLOSSARY.md`. For each new or changed rule, search those places for its subject and the words other docs use for it (for example "fuzzy", "draft" and "review" for a rule about fuzzy entries), and read each hit against the new rule.
- **An ADR names its evidence.** A claim that a decision rests on says how it is known: observed in a test (with versions and date), or read from source code or docs (with where). Only observed claims are called confirmed.
