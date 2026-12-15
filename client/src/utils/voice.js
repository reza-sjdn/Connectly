// Helpers for voice messages: what the browser can record, and the waveform (the little bars of the bubble).

export const MAX_VOICE_SECONDS = 10 * 60;   // the server accepts up to 1 hour (ChatAttachmentFile.MaxVoiceSeconds); 10 minutes is plenty for a chat
export const MIN_VOICE_SECONDS = 1;         // shorter recordings are treated as an accidental tap and dropped
export const WAVE_BARS = 48;                // keep the server's limit in mind: it stores at most 128 bytes

// Chrome / Edge record WebM, Firefox records Ogg, Safari records MP4. The server accepts all three.
const MIME_CANDIDATES = ['audio/webm;codecs=opus', 'audio/ogg;codecs=opus', 'audio/mp4', 'audio/webm'];

export const canRecordVoice = () => typeof window !== 'undefined' && typeof window.MediaRecorder !== 'undefined';

export function pickRecorderMime() {
  if (!canRecordVoice()) return '';
  return MIME_CANDIDATES.find((t) => window.MediaRecorder.isTypeSupported(t)) ?? '';
}

export function extensionForMime(mime = '') {
  if (mime.includes('ogg')) return '.ogg';
  if (mime.includes('mp4')) return '.m4a';
  return '.webm';
}

// ---------- waveform ----------
/**
 * levels: loudness samples (0..1) taken while recording, any length.
 * Returns WAVE_BARS bytes (0..255): the loudest sample of each slice, scaled so a quiet voice still fills the bubble.
 */
export function buildWaveform(levels, bars = WAVE_BARS) {
  const out = new Uint8Array(bars);
  const n = levels.length;
  if (n === 0) return out.fill(24);

  const peaks = [];
  for (let i = 0; i < bars; i += 1) {
    const start = Math.min(n - 1, Math.floor((i * n) / bars));
    const end = Math.max(start + 1, Math.floor(((i + 1) * n) / bars));
    let peak = 0;
    for (let j = start; j < end && j < n; j += 1) peak = Math.max(peak, levels[j]);
    peaks.push(peak);
  }
  const max = Math.max(...peaks, 0.001);
  peaks.forEach((p, i) => { out[i] = Math.round(Math.max(0.08, Math.sqrt(p / max)) * 255); });   // sqrt: closer to how loudness is heard
  return out;
}

export function encodeWaveform(bytes) {
  let binary = '';
  bytes.forEach((b) => { binary += String.fromCharCode(b); });
  return btoa(binary);
}

/** base64 -> bars between 0 and 1, or null when missing / broken. */
export function decodeWaveform(b64) {
  if (!b64) return null;
  try {
    const raw = atob(b64);
    if (raw.length === 0) return null;
    return Array.from(raw, (c) => c.charCodeAt(0) / 255);
  } catch { return null; }
}

// Messages sent before waveforms existed (or from another client) still get a stable, natural-looking shape.
export function fallbackBars(seed = '', count = WAVE_BARS) {
  let h = 2166136261;
  for (let i = 0; i < seed.length; i += 1) { h ^= seed.charCodeAt(i); h = Math.imul(h, 16777619); }
  return Array.from({ length: count }, () => {
    h ^= h << 13; h ^= h >>> 17; h ^= h << 5;           // xorshift
    return 0.25 + ((h >>> 0) % 1000) / 1000 * 0.6;
  });
}

export const barsFor = (waveform, seed) => decodeWaveform(waveform) ?? fallbackBars(seed);

// ---------- the voice a sender just recorded is kept in memory, so playing their own message needs no download ----------
const primed = new Map();   // api path -> Blob
export function primeVoice(path, blob) {
  primed.set(path, blob);
  while (primed.size > 20) primed.delete(primed.keys().next().value);
}
export const primedVoice = (path) => primed.get(path) ?? null;
export const clearVoiceCache = () => primed.clear();
