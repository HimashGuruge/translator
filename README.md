# සිංහල → English Translator

A personal, single-page web app that translates **Sinhala to English** using Google Gemini, with a personal dictionary that learns your words and suggests them as you type. Everything runs on your own PC: a tiny local server serves the page, and your keys, dictionary and history stay in your browser.

![Main view](docs/01-main-view.png)

![Translation in action](docs/04-translation.png)

---

## Features

### Translation

1. **Sinhala → English translation** powered by Google Gemini. Pick the model in Settings:
   - `gemini-3.5-flash-lite` — fast, recommended
   - `gemini-3.8-flash` — highest quality
   - `gemini-3.6-flash` — stable
2. **Multiple API keys with automatic fallback.** Paste one key per line; the app tries them in order and switches to the next one if a key fails.
3. **NVIDIA backup provider.** If all Gemini keys fail, the app automatically tries NVIDIA (Nemotron-3 Ultra model) as a backup.
4. **Output tools:** `🔊 Speak` reads the English aloud, `📋 Copy` copies it. The translation is also copied to the clipboard automatically when it is ready.

### Next-word typing hints

![Typing hints](docs/03-typing-hints.png)

1. **Instant local hints.** Words from your personal dictionary that match what you are typing appear as faded "ghost text" inside the box — no API call needed, they work offline.
2. **AI suggestions.** The app also asks the model for likely next words when you pause typing.
3. **Keyboard-first picking.** Press `Tab` or `1` to accept the first suggestion, `2` / `3` to pick another, `Esc` to hide the picker.
4. **Undo and "not this" memory.** Every acceptance or rejection can be undone, and rejected suggestions are not offered again for a while.

### Personal dictionary — the app learns you

![Settings and dictionary](docs/02-settings.png)

1. **Words are learned automatically** from your typing and from hints you accept.
2. **Categories** (common / name / place / technical / others) — click a word's badge to change it, `✗` to remove it.
3. **Export / Import / Reset** — keep a full backup of your dictionary (words, phrases, activity) or merge one back in.
4. **Learning boost** — choose how strongly a picked hint boosts that word (Gentle +1 / Normal +2 / Strong +4).
5. **Learning dashboard** — a small report of what the app knows about you.
6. Words decay slowly if unused, so old words never crowd out new ones.

### History

![History](docs/05-history.png)

1. **Recent translations are saved** in your browser and listed under `🕘 History`, newest first.

### Quality of life

1. **Ctrl + Enter** inside the box translates quickly.
2. **🧹 Clean** empties the text box; **📋 Paste** helps when the browser blocks clipboard access.
3. **Everything is local.** Keys, dictionary and history live in your browser's localStorage. Text is sent only to Google (or NVIDIA, as backup) for translation — nothing else.

---

## How it works

```
open-translator.vbs   →  starts translator-server.js (hidden)  →  opens your browser
                              │
                              ├─ serves sinhala-to-english.html on http://localhost:<port>
                              ├─ fills the API key boxes from the local .env file
                              └─ remembers the chosen port in translator-port.txt
```

- **`sinhala-to-english.html`** — the whole app: UI, translation logic, hints, dictionary, history. No build step, no frameworks to install (Tailwind and fonts load from CDNs).
- **`translator-server.js`** — a zero-dependency Node server. It exists so the page has a real `localhost` address, which lets Chrome *remember* the clipboard permission instead of asking every time. It also reads `.env` and injects your keys into the page at serve time — the keys never live inside the HTML file.
- **`open-translator.vbs`** — double-click launcher: starts the server hidden (no black window), waits for the port, opens the default browser.
- **`.env`** — your real API keys. **Git-ignored, never committed.** See [Keys](#keys) below.

## Getting started

1. **Install Node.js** (the server needs it). The launcher (`open-translator.vbs`) is Windows-only; the page itself works in any browser.
2. **(Optional, recommended) add your keys once** so the app is ready the moment it opens:
   - copy `.env.example` to `.env` in this folder
   - fill in `GEMINI_KEYS` (comma separated, one per line order) and `NVIDIA_KEY`
   - free Gemini keys: <https://aistudio.google.com/app/apikey>
3. **Run it:** double-click `open-translator.vbs` (or run `node translator-server.js` and open the URL it prints).
4. **No `.env`? No problem.** Open Settings in the app and paste your keys there — they are saved in your browser only.

## Keys

- The real keys live in **`.env`**, which is listed in `.gitignore` and is **never pushed** to GitHub.
- The server injects them into the page at serve time; the HTML file in this repo contains **no keys**.
- Keys you paste into the Settings panel are saved in your browser's localStorage and sent only to Google / NVIDIA.
- `.env.example` is the template — copy it, fill it, and it stays on your PC.

## Project structure

| File | What it is |
| --- | --- |
| `sinhala-to-english.html` | The app itself — UI + all logic |
| `translator-server.js` | Zero-dependency local server; serves the page, injects keys from `.env` |
| `open-translator.vbs` | Launcher: starts the server hidden, opens the browser |
| `translator-port.txt` | The port the running server picked (written by the server) |
| `.env.example` | Template for your `.env` (no real keys) |
| `.env` | Your real keys — **git-ignored, never committed** |
| `sinhala-to-english.backup-*.html` | Older snapshots of the app, kept for reference |
| `docs/` | The screenshots used in this README |

## Screenshots

| | |
| --- | --- |
| ![Main view](docs/01-main-view.png) | ![Settings](docs/02-settings.png) |
| Main view | Settings — keys, model, personal dictionary |
| ![Typing hints](docs/03-typing-hints.png) | ![Translation](docs/04-translation.png) |
| Next-word hints while typing | A real translation |
| ![History](docs/05-history.png) | |
| Recent translations | |