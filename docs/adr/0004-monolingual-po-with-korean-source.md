# Monolingual PO translation files, with Korean as the Weblate source

Korean is the game's source language ([ADR-0003](0003-korean-is-the-source-language.md)), so every other language is a translation of the Korean text, and a line with no translation in the player's language shows its Korean text. We store translations as **monolingual gettext PO files**: each message ID is an ASCII key, never the Korean text, and each language has its own file. Each feature has a Korean `ko.po` as its source file, with `en.po` and later languages next to it. **Weblate** is the translation tool. It uses the Korean file as its "monolingual base language file". Korean can be edited in the repo or in Weblate.

## Rules this decision brings

- **Keys, not Korean, are the message IDs.** Code, scenes and resources refer to a line by its key, so the keys stay ASCII as ADR-0003 requires, and two identical Korean lines can still get different translations.
- **The game falls back to Korean.** The fallback locale is `ko`. The game still starts in the OS language.
- **Korean is edited in the repo or in Weblate.** Weblate gives a GUI for small tweaks that would otherwise have to be described to an agent session. Two risks are left to how the user works, not to tooling:
  - When a Korean edit in Weblate changes a line's meaning, the user marks that line's translations "Needs editing" (편집 필요) by hand.
  - Korean edits in Weblate and in the repo are done one after another, each finished before the next starts, so Weblate's pulls don't conflict.
- **Unreviewed translations go in fuzzy.** A translated line in any language that the user hasn't reviewed (in chat, a PR or Weblate) is committed with `#, fuzzy`. A line the user has reviewed goes in non-fuzzy, whoever wrote it. Godot skips fuzzy entries, so players see Korean until the user has reviewed the translation, and "not yet reviewed" and "Korean changed since review" are one state in one Weblate queue.

## Considered Options

- **CSV translation files.** Rejected: there is no translator tooling for them, and long dialogue lines make rough diffs.
- **Bilingual PO, with the Korean text as the message ID.** Rejected:
  - Every edit to a Korean line changes the message ID, so its English translation is reattached only by msgmerge's guess at the closest old ID, or lost.
  - It puts Korean text in C# and resource files.
  - It breaks the stable line IDs that visual-novel features (such as remembering which lines were read) rely on.
  - Identical Korean lines share one message ID, so they can only have one translation.

## Stale English shows Korean (confirmed)

When a Korean line changes, its English must not silently go stale. This was an assumption until #13 tested it on Weblate 2026.11.2 and Godot 4.7.2 (2026-11-28):

- **Weblate flags it.** After a commit that changed only a Korean line in `ko.po`, Weblate marked that line's English "Needs editing (Needs rewriting)" and left the other lines Translated. Weblate's source shows no component setting that turns this off.
- **It writes plain `#, fuzzy`.** Weblate's commit added `#, fuzzy` above the entry and kept the old English text; it wrote no `#|` previous-text lines. It also fills in `en.po`'s header (translator, team, generator).
- **Godot shows the Korean.** With fallback `ko` and the player in English, Godot skipped the fuzzy entry and showed the new Korean line, never the outdated English or the key. An empty English entry falls back the same way.
- **Fuzzy drafts round-trip.** An `en.po` entry committed as `#, fuzzy` arrives in Weblate as "Needs editing", and approving it there removes the mark in Weblate's next commit.

One gap: Weblate compares per pull, not per commit. If a line's Korean and its English both change between two pulls, even in separate commits, Weblate takes the English as already updated and doesn't flag it. Marking unreviewed translations fuzzy (above) covers this, because the new English arrives flagged anyway.

#13 tested Korean that arrives from the repo, not Korean edited inside Weblate. The first risk under "Korean is edited in the repo or in Weblate" covers that case.
