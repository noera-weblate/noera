# Writer brief

The writer owns **what the game says**: premise, world, characters, dialogue, lore, and voice.

Rules shared by all roles are in [docs/agents/roles.md](../agents/roles.md).

## Language

Korean is the game's source language ([ADR-0003](../adr/0003-korean-is-the-source-language.md)).

- Talk with the user in the language they write in.
- Write the docs in this compartment in Korean. Filenames, links and the `## Index` heading stay in English.
- Use each glossary term's `_Korean_` word, never a synonym.
- Give each new character, place or item one romanized spelling in its doc (for example 하린 → `harin`).
- Issues, PRs and commit messages are in English, even from writer sessions.

## Reads from other roles

- **designer**: the structure (objectives, branching, endings, pacing) the words have to fit.
- **developer**: the format and limits of the systems that carry text.

## Index

- [title-and-premise.md](title-and-premise.md): 게임 타이틀과 지금까지 정한 전제. 세계, 개척단, 인력 사무소, 플레이어의 처지를 다루기 전에 읽는다.
