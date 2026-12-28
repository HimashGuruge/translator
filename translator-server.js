// Tiny local server for the Sinhala <-> English translator app.
// Serves C:\Users\Himash\translator\sinhala-to-english.html at http://localhost:<port>.
// Running on localhost gives the page a real web address, so Chrome can
// REMEMBER the clipboard permission ("Allow") instead of asking every time.
// Only listens on your own PC - nothing is exposed to the internet.

const http = require('http');
const fs = require('fs');
const path = require('path');

const APP_FILE = path.join(__dirname, 'sinhala-to-english.html');
const POPUP_FILE = path.join(__dirname, 'translator-popup.html');
const PORT_FILE = path.join(__dirname, 'translator-port.txt');
const ENV_FILE = path.join(__dirname, '.env');
const START_PORT = 8899;
const MAX_PORT = START_PORT + 20;

// --- Secrets from .env (local only, never committed) ---
// Reads simple KEY=VALUE lines from .env next to this file.
// Hand-rolled parser on purpose — no extra packages needed.
function loadEnv() {
  const env = {};
  try {
    const text = fs.readFileSync(ENV_FILE, 'utf8');
    for (const line of text.split(/\r?\n/)) {
      const t = line.trim();
      if (!t || t.startsWith('#')) continue;
      const eq = t.indexOf('=');
      if (eq === -1) continue;
      const key = t.slice(0, eq).trim();
      let val = t.slice(eq + 1).trim();
      // strip matching surrounding quotes if present
      if ((val.startsWith('"') && val.endsWith('"')) ||
          (val.startsWith("'") && val.endsWith("'"))) {
        val = val.slice(1, -1);
      }
      env[key] = val;
    }
  } catch (e) { /* no .env — keys must be pasted into the app instead */ }
  return env;
}

// Fill the app's key boxes from .env at serve time, so the keys never need
// to live inside the HTML file. If .env is missing or empty, the page is
// served unchanged and the user pastes keys into the Settings panel.
function injectKeys(html) {
  const env = loadEnv();
  const gemini = (env.GEMINI_KEYS || '')
    .split(',')
    .map(s => s.trim())
    .filter(s => s.length > 0);
  if (gemini.length) {
    html = html.replace(
      /(<textarea id="apiKeys"[^>]*>)[\s\S]*?(<\/textarea>)/,
      (m, open, close) => open + gemini.join('\n') + close
    );
  }
  if (env.NVIDIA_KEY) {
    html = html.replace(
      /(<input id="nvidiaKey"[^>]*?)value="[^"]*"/,
      (m, open) => open + 'value="' + env.NVIDIA_KEY + '"'
    );
  }
  return html;
}

const server = http.createServer((req, res) => {
  // Minimal pop-up window version (opened by the Ctrl+Alt+T hotkey helper)
  if ((req.url || '').split('?')[0] === '/popup') {
    fs.readFile(POPUP_FILE, (err, data) => {
      if (err) {
        res.writeHead(500, { 'Content-Type': 'text/plain; charset=utf-8' });
        res.end('Could not read the popup file.');
        return;
      }
      res.writeHead(200, {
        'Content-Type': 'text/html; charset=utf-8',
        'Cache-Control': 'no-store, no-cache, must-revalidate'
      });
      res.end(injectKeys(data.toString('utf8')));
    });
    return;
  }
  fs.readFile(APP_FILE, (err, data) => {
    if (err) {
      res.writeHead(500, { 'Content-Type': 'text/plain; charset=utf-8' });
      res.end('Could not read the app file.');
      return;
    }
    res.writeHead(200, {
      'Content-Type': 'text/html; charset=utf-8',
      // Never cache: the browser must always load the newest version of the app
      'Cache-Control': 'no-store, no-cache, must-revalidate'
    });
    res.end(injectKeys(data.toString('utf8')));
  });
});

function tryPort(port) {
  server.once('error', (e) => {
    if (e.code === 'EADDRINUSE' && port < MAX_PORT) {
      tryPort(port + 1); // port busy - try the next one
    } else {
      console.error('Server error: ' + e.message);
      process.exit(1);
    }
  });
  server.listen(port, () => {
    // Remember the chosen port so the launcher can open the right URL
    fs.writeFileSync(PORT_FILE, String(port));
    console.log('Translator running at http://localhost:' + port);
  });
}

tryPort(START_PORT);