# Popup Features (History + Hints + Speak) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add Speak, History, and typing-hint chips to the Ctrl+Alt+T popup translator.

**Architecture:** All changes go into the single file `translator-popup.html` (one inline
`<script>` block). Logic is ported from `sinhala-to-english.html` (read-only reference) and
adapted to the popup's small layout. History shares the main app's localStorage key so both
views stay in sync.

**Tech Stack:** Plain HTML/CSS/JS (no frameworks), Web Speech API, Gemini API (keys already
injected by `translator-server.js`), localStorage.

**Spec:** `docs/superpowers/specs/2026-12-29-popup-features-design.md`

**Testing approach:** This is a single-file HTML app with no test framework. Each task is
verified in a real browser with `agent-browser` (session name `popupfeat`) against
`http://localhost:8899/popup`. Commands and expected outputs are given per step.

## Global Constraints

- Window title stays exactly `Sinhala → English Translator`.
- Hidden key boxes keep id-first tag order; the comment above them must not contain the
  literal strings `textarea id="apiKeys"` or `input id="nvidiaKey"`.
- Enter-only translation is preserved; the auto-update script comparison keeps working
  (all code stays in the single existing inline `<script>` block).
- History: key `sinhala_translator_history`, item `{s, o, d:'si2en', t}`, max 30, newest first.
- Only `translator-popup.html` is modified and committed (plus these docs, by path).
- Never modify or commit: `sinhala-to-english.html`, `translator-server.js`, `README.md`,
  `translator-port.txt`, `english-words.js`, or any other user-uncommitted file.
- Server runs at `http://localhost:8899`; restart it only if it is not running.

## Review Focus

- History item clicked while a translation is in flight → the late result must NOT
  overwrite the loaded item (reuse the `runId` guard; also reset `translating`).
- Clear while hints visible / history open → chips hide, panel closes.
- Hint request with no API key, or server down → stay silent, no error shown.
- Hint answer arrives after the text changed → discarded (reqId + text check).
- Singlish vs Sinhala style: suggestions match the style of the last typed word.

---

### Task 1: Speak button — CANCELLED

> **Cancelled by user 2026-12-29 ("do not need speaker").** Commit 5640d6a reverted in
> 004beac. Do not implement. Task 2 no longer consumes `stopSpeaking()`.

**Files:**
- Modify: `translator-popup.html`

**Interfaces:**
- Produces: `stopSpeaking()` — cancels speech and resets the button label. Used by Task 2
  (history load) and the Clear/Esc handlers.
- Produces: `#speakBtn` element; label toggles between `🔊 Speak` and `⏹ Stop`.

- [ ] **Step 1: Add the button + CSS**

In the `.outLabel` row (`<div class="outLabel">English</div>`) add a right-aligned button:
`<button id="speakBtn" type="button" title="Read the translation aloud">🔊 Speak</button>`.
Make `.outLabel` a flex row (`display:flex; align-items:center; justify-content:space-between;`)
and style `#speakBtn` like the footer buttons but smaller (font-size 12px, padding 3px 10px).

- [ ] **Step 2: Add the JS**

Port the main app's speak logic (sinhala-to-english.html L2700–2724) adapted to one button:
`stopSpeaking()` sets `speechSynthesis.cancel()` (if supported and speaking) and resets the
label. Click handler: unsupported browser → `setStatus('Read-aloud is not supported here.', 'err')`;
already speaking → `stopSpeaking()`; output has the `placeholder` class or empty text → return;
otherwise create a `SpeechSynthesisUtterance` of `output.textContent`, `lang='en-US'`, pick the
matching voice from `speechSynthesis.getVoices()`, reset label on `onend`/`onerror`, speak,
set label to `⏹ Stop`.

- [ ] **Step 3: Wire stop into Clear and Esc**

Call `stopSpeaking()` at the start of the Clear handler and in the Esc handler.

- [ ] **Step 4: Verify in browser**

Run: `agent-browser --session popupfeat open "http://localhost:8899/popup"`
- `agent-browser --session popupfeat eval "document.getElementById('speakBtn').textContent"` → `🔊 Speak`
- Click `#speakBtn` with empty output → label stays `🔊 Speak` (no-op).
- Translate something (fill `#input`, dispatch Enter keydown, wait), then click `#speakBtn`
  → label becomes `⏹ Stop`; click again → back to `🔊 Speak`.
- `node --check` on the extracted script → OK.

- [ ] **Step 5: Commit**

```bash
git add translator-popup.html
git commit -m "popup: add Speak button (read translation aloud)"
```

---

### Task 2: History panel — CANCELLED

> **Cancelled by user 2026-12-29 ("remove history thing").** Implemented in commit
> 6de952b, then removed from the popup. Do not re-implement.

**Files:**
- Modify: `translator-popup.html`

**Interfaces:**
- Consumes: `runId`/`translating` (existing translate guard). (Task 1's `stopSpeaking()` is
  cancelled — nothing to stop.)
- Produces: `loadHistory() -> Array<{s,o,d,t}>`, `saveHistoryItem(src, out)`,
  `timeAgo(t) -> string`, `escapeHtml(s) -> string`, `renderHistory()`,
  `#histBtn`, `#histPanel`, `closeHistPanel()`.

- [ ] **Step 1: Restructure the output area**

Wrap the `.outLabel` row and `#output` in `<div class="outWrap">` with
`position:relative; flex:1; min-height:0; display:flex; flex-direction:column;`.
Add `<div id="histPanel" class="hidden">` inside `.outWrap` after `#output`, styled
`position:absolute; inset:0;` with a header row (`History (n)` + ✕ close button) and a
scrollable list. Add a `.hidden{display:none}` rule.

- [ ] **Step 2: Add the footer button**

Add `<button id="histBtn" type="button" title="History">🕘</button>` before `#clearBtn`;
style like the other footer buttons (icon-only padding is fine).

- [ ] **Step 3: Add the history JS**

Port from the main app (L2745–2800), adapted:
- `LS_HISTORY = 'sinhala_translator_history'`; `loadHistory()` parses the JSON (fallback `[]`).
- `saveHistoryItem(src, out)` unshifts `{s:src, o:out, d:'si2en', t:Date.now()}`, caps at 30,
  saves, re-renders.
- `timeAgo(t)` — same wording as the main app ("just now", "n min ago", "n hr ago", "n days ago").
- `escapeHtml(s)` — minimal (& < > " ').
- `renderHistory()` — fills the panel list; empty state text "No translations yet — your
  recent ones will appear here automatically."; each row shows English (bold), Sinhala
  (muted), timeAgo, and a ✕ delete button; header count updates.
- Row click → `runId++; translating=false;` load `h.s` into input, `h.o` into
  output (remove `placeholder`, add `fade`), `closeHistPanel()`, focus input.
  ✕ click → splice item, save, re-render (stopPropagation so it does not load the row).
- `#histBtn` click toggles the panel (render on open). `closeHistPanel()` hides it.
- On successful translation (after output is written): `saveHistoryItem(text, result)` and
  `closeHistPanel()`.

- [ ] **Step 4: Verify in browser**

- Seed history: `agent-browser --session popupfeat eval "localStorage.setItem('sinhala_translator_history', JSON.stringify([{s:'ස්තූතියි',o:'Thank you',d:'si2en',t:Date.now()-120000}]))"` then reload.
- Click `#histBtn` → panel visible, one row, header shows `(1)`, row shows "2 min ago".
- Click the row → input = `ස්තූතියි`, output = `Thank you`, panel closed.
- Reopen, click ✕ → `(0)` / empty-state text.
- Translate something → history length in localStorage grows by 1.
- `node --check` on the extracted script → OK.

- [ ] **Step 5: Commit**

```bash
git add translator-popup.html
git commit -m "popup: add History panel (shared with main app)"
```

---

### Task 3: Typing hints (chips)

**Files:**
- Modify: `translator-popup.html`

**Interfaces:**
- Consumes: `getKeys()` (existing), `fetchWithTimeout()` (existing).
- Produces: `#hintBar`, `scheduleHint()`, `requestHint()`, `buildHintPrompt(text)`,
  `parseHintWords(answer, typedText)`, `insertAtCursor(text)`, `hideHints()`.

- [ ] **Step 1: Add the hint bar + CSS**

Add `<div id="hintBar" class="hidden"></div>` directly after the `#input` textarea.
Style: flex row, wrap, gap 6px, margin-top 8px; `.hintChip` — small rounded chip
(accent-soft background, accent-deep text, font-size 13px, padding 3px 10px, cursor pointer).

- [ ] **Step 2: Port the hint prompt + parser**

`buildHintPrompt(text)` — port the main app's core prompt (L1909–1936) WITHOUT the
vocabulary/phrase lines (no learning system in the popup): keep the Singlish/Sinhala style
rules, "single word" rule, and "Return ONLY a JSON array of up to 3 words".
`parseHintWords(answer, typedText)` — port L1867–1905 as-is (strip code fences, JSON parse
with line fallback, style filter against the last typed word, dedupe, max 3). The popup's
textarea is already named `input`, so the fallback works unchanged.

- [ ] **Step 3: Add the hint engine JS**

State: `hintOn=true`, `suggestions=[]`, `hintTimer=null`, `lastHintText=null`, `hintReqId=0`,
`hintKeyIdx=0`, `hintCtrl=null`, `hintCache=new Map()`.
- `scheduleHint()` — clear timer; text < 2 chars after trim → `hideHints()`; cache hit →
  render immediately; same text as in-flight request → return; else `setTimeout(requestHint, 600)`.
- `requestHint()` — bail if `!hintOn` or text === `lastHintText`; no keys → return silently;
  `const myReq = ++hintReqId`; abort previous `hintCtrl`; loop keys from `hintKeyIdx`:
  POST Gemini `MODEL` with `buildHintPrompt(text)`, `temperature:0.3, maxOutputTokens:60`,
  8 s timeout via `fetchWithTimeout`; on success parse with `parseHintWords(answer, text)`;
  if `myReq !== hintReqId` or `input.value !== text` → return; cache (cap 50, evict oldest);
  render chips; `hintKeyIdx = k`; return. After all keys fail → `hintKeyIdx = 0`, stay silent.
- `renderHints(words)` — fill `#hintBar` with chips (escapeHtml each word); show the bar;
  store `suggestions = words`.
- Chip click → `insertAtCursor(word)` (insert at selectionStart/End, move caret, focus input),
  then `scheduleHint()`.
- `hideHints()` — clear bar, hide it, `suggestions=[]`.
- `input` listener: `scheduleHint()` on every `input` event (no learning — the main app's
  learnOnBoundary/phrase learning is intentionally NOT ported).
- Clear handler: call `hideHints()`.

- [ ] **Step 4: Verify in browser**

- Type `ස්තූ` into `#input` (fill), wait ~3 s (0.6 s debounce + API call) → `#hintBar`
  visible with 1–3 chips (requires the API keys in `.env`; if the bar stays hidden, check
  the server log / key injection before assuming a code bug).
- Click a chip → the word is inserted into the input at the cursor; input focused.
- Type a second character → chips refresh (bar may hide briefly, then reappear).
- Click Clear → hint bar hidden.
- `node --check` on the extracted script → OK.

- [ ] **Step 5: Commit**

```bash
git add translator-popup.html
git commit -m "popup: add typing hint chips (AI next-word suggestions)"
```

---

### Task 4: Full regression pass

**Files:**
- Verify only: `translator-popup.html`

- [ ] **Step 1: Syntax + served content**

Extract the inline script, `node --check` → OK. Fetch `http://localhost:8899/popup` and
confirm it contains `histPanel` and `hintBar`, does NOT contain `speakBtn` (Speak was
cancelled), and has exactly one `addEventListener('input'` — the hint listener, which
clears stale chips and calls `scheduleHint`.

- [ ] **Step 2: End-to-end in browser**

Fresh session: type Sinhala → chips appear → Enter → translation appears, saved to history,
panel closed → 🕘 shows it → click item → loads → Clear wipes everything
(input, output, status, chips hidden).

- [ ] **Step 3: Confirm Enter-only behaviour is intact**

Fill `#input`, wait 2 s → output stays placeholder. Dispatch Enter → translates.

- [ ] **Step 4: Commit (if any fixups were needed)**

```bash
git add translator-popup.html
git commit -m "popup: regression fixes for features pass"
```