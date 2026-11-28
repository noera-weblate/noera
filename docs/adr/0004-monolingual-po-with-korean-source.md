# Monolingual PO translation files, with Korean as the Weblate source

Korean is the game's source language ([ADR-0003](0003-korean-is-the-source-language.md)), so every other language is a translation of the Korean text, and a line with no translation in the player's language shows its Korean text. We store translations as **monolingual gettext PO files**: each message ID is an ASCII key, never the Korean text, and each language has its own file. Each feature has a Korean `ko.po` as its source file, with `en.po` and later languages next to it. **Weblate** is the translation tool. It uses the Korean file as its "monolingual base language file", with editing of that file in Weblate turned off, so Korean is only ever changed in the repo.

## Rules this decision brings

- **Keys, not Korean, are the message IDs.** Code, scenes and resources refer to a line by its key, so the keys stay ASCII as ADR-0003 requires, and two identical Korean lines can still get different translations.
- **The game falls back to Korean.** The fallback locale is `ko`. The game still starts in the OS language.
- **Korean is edited only in the repo**, never in Weblate.

## Considered Options

- **CSV translation files.** Rejected: there is no translator tooling for them, and long dialogue lines make rough diffs.
- **Bilingual PO, with the Korean text as the message ID.** Rejected:
  - Every edit to a Korean line marks its English translation fuzzy. Godot skips fuzzy entries, so English players would see Korean until someone re-reviewed the line.
  - It puts Korean text in C# and resource files.
  - It breaks the stable line IDs that visual-novel features (such as remembering which lines were read) rely on.
  - Identical Korean lines share one message ID, so they can only have one translation.

## Unconfirmed assumption

We assume that when a Korean source line changes, Weblate marks its English translation as needing editing. This is what keeps English from silently going stale without the fuzzy problem above. The Weblate setup ticket (#13) tests it; if it turns out to be false, this decision is reopened.
