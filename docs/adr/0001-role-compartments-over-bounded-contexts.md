# Role compartments over bounded contexts

The project's docs serve three roles (developer, designer, writer), and we wanted each role's sessions to load only what that role needs. We split the docs into one compartment per role, each owned and written by that role alone, over a single shared `GLOSSARY.md` and a single `docs/adr/` sequence. A role is a loading boundary, not a language boundary: "Quest" has one definition that all three roles use.

## Considered Options

- **A glossary per role** (the multi-context layout with `GLOSSARY-MAP.md`). Rejected: the roles hand work to each other constantly, and three definitions of every core noun would drift apart.
- **Hard walls between compartments.** Rejected: a role that cannot read another's docs needs copies of their facts, and copies go stale. Roles read across compartments when a task crosses over, and write only in their own.
- **ADR folders per role.** Rejected: the decisions that matter most (for example a silent protagonist) constrain all three roles at once.
