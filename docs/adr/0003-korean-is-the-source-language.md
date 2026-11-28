# Korean is the game's source language

The writer writes the story in Korean, but the repo is run in English. We make **Korean the game's source language**: player-facing text is written in Korean first, and every other language, English included, is a translation of it. A visual novel's voice lives in the language it was written in, and drafting in Korean only to have it rewritten into English before anything runs would put a translation step between the writer and every change.

## Rules this decision brings

- **Content in Korean, bookkeeping in English.** Game text and the writer compartment (`docs/writer/`) are written in Korean. `GLOSSARY.md`, ADRs, the other compartments, issues, PRs and commit messages stay in English, because every role relies on them and the tooling parses them.
- **One Korean word per glossary term.** Each `GLOSSARY.md` term carries a `_Korean_` line, and Korean drafts and game text use that word and no synonym, so the English and Korean vocabularies stay one-to-one.
- **Paths stay ASCII.** Filenames, links, the `## Index` heading in briefs, and translation keys are English or romanized.
- **Each named thing gets one romanized spelling** (for example 하린 → `harin`) when it is created, recorded in its writer doc. Keys, filenames and code use that spelling.
- **English waits.** English text is drafted by agent sessions and reviewed by the writer once the Korean text has settled, not alongside it.

## Considered Options

- **English as source, Korean only for drafts.** Rejected: every draft would need translating before it can ship or be tested, and the shipped voice would be a translation of the writer's.
- **Both languages written by hand, neither the source.** Rejected: with no source, the two versions drift and nothing says which one is right.
- **Korean everywhere, including shared docs and GitHub.** Rejected: the shared layer and GitHub are read by every role and by CI, and changing their language buys the writer nothing that a Korean term on each glossary entry doesn't.
