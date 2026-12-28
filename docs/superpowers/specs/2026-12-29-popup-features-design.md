# Popup Features Design — History, Typing Hints, Speak

**Date:** 2026-12-29
**Status:** Approved by user via MCQ (all four recommended options chosen)

> **Update (2026-12-29, after approval):** the user removed the Speak feature
> ("do not need speaker"). Reverted in commit 004beac. Speak references below are removed.
>
> **Update 2 (2026-12-29):** the user removed the History feature ("remove history
> thing"). The History panel was implemented (commit 6de952b) and then removed from
> the popup. History references below describe code that no longer exists there.

## Intent

Bring three features from the main app (`sinhala-to-english.html`) into the small
Ctrl+Alt+T popup (`translator-popup.html`) without bloating it. The popup stays
compact (460×640) and fast.

## Goals

- **History** — browse, load, and delete recent translations; share the list with the main app.
- **Typing hints** — suggest the next word(s) while typing Sinhala or Singlish.

## Non-goals

- No dictionary panel, no Master Prompt, no settings in the popup (user's earlier choice).
- No ghost text / Tab picker / undo in the popup — hints are clickable chips only.
- No personal learning system in the popup (the main app keeps that).

## Constraints

- Window title must stay exactly `Sinhala → English Translator` (the hotkey helper matches on it).
- Hidden key boxes (`#apiKeys`, `#nvidiaKey`) keep their id-first tag order; the explanatory
  comment must not spell out full tag names (server injection regex would match the comment).
- Enter-only translation behaviour must be preserved.
- The auto-update check compares the last inline `<script>` text — all new code stays in that
  single script block.
- History uses the shared key `sinhala_translator_history`, item shape `{s, o, d, t}`,
  max 30 items, newest first (same as the main app, so both stay in sync).
- Only `translator-popup.html` is modified. `sinhala-to-english.html` and the user's other
  uncommitted files are never touched or committed.

## Decisions (user MCQ, 2026-12-29)

1. **Hints:** clickable chips under the input (not ghost text + Tab).
2. **History panel:** slides over the output area when 🕘 is clicked.
3. **History item click:** loads Sinhala into the input and English into the output
   (same as the main app).

(The Speak-button placement decision was withdrawn with the feature.)

## Layout

```
┌──────────────────────────────────────┐
│ Sinhala → English     Ctrl+Alt+T/Esc │
│ ┌──────────────────────────────────┐ │
│ │ type Sinhala here…               │ │
│ └──────────────────────────────────┘ │
│ [යනවා] [කොහොමද] [නැහැ]   ← hint chips│  (only while typing)
│ ENGLISH                              │
│ ┌──────────────────────────────────┐ │
│ │ translation output               │ │
│ │  (history panel covers this      │ │
│ │   area while open)               │ │
│ └──────────────────────────────────┘ │
│ status…            [🕘] [Clear] [Copy]│
└──────────────────────────────────────┘
```

## Behaviour details

- **History:** 🕘 toggles the panel over the output area. Each row shows the English
  (bold), the Sinhala (muted), and "n min ago"; ✕ deletes the row. Clicking a row loads
  it and closes the panel. A new successful translation also closes the panel. Saving
  happens on every successful popup translation.
- **Hints:** after a 0.6 s typing pause with 2+ characters, ask Gemini for up to 3 next
  words (same prompt style as the main app, minus the personal-vocabulary lines). Chips
  appear under the input; clicking one inserts it at the cursor. Results are cached per
  text; newer requests supersede older ones; no API key or server down → stay silent.
  Clear hides the chips.