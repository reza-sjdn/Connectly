import { apiBlob } from '../api/client.js';
import { clearVoiceCache } from './voice.js';

export const MAX_FILE_BYTES = 50 * 1024 * 1024;   // keep in sync with ChatAttachmentFile.MaxBytes on the server
export const MAX_FILES_PER_SEND = 10;

// ---------- formatting ----------
export function formatBytes(n) {
  if (!Number.isFinite(n) || n < 0) return '';
  if (n < 1024) return `${Math.round(n)} B`;
  const units = ['KB', 'MB', 'GB'];
  let v = n / 1024;
  let i = 0;
  while (v >= 1024 && i < units.length - 1) { v /= 1024; i += 1; }
  return `${v >= 100 || Number.isInteger(v) ? Math.round(v) : v.toFixed(1)} ${units[i]}`;
}

export function formatDuration(sec) {
  if (!Number.isFinite(sec) || sec < 0) return '0:00';
  const s = Math.floor(sec);
  const h = Math.floor(s / 3600);
  const m = Math.floor((s % 3600) / 60);
  const r = String(s % 60).padStart(2, '0');
  return h > 0 ? `${h}:${String(m).padStart(2, '0')}:${r}` : `${m}:${r}`;
}

export const fileExtension = (name = '') => (name.includes('.') ? name.split('.').pop().slice(0, 5).toUpperCase() : '');
export const baseName = (name = '') => (name.includes('.') ? name.slice(0, name.lastIndexOf('.')) || name : name);

// ---------- what is this file? (only used to draw the preview while uploading; the SERVER decides the real kind) ----------
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif'];
const VIDEO_TYPES = ['video/mp4', 'video/webm', 'video/quicktime'];
const VIDEO_EXT = /\.(mp4|m4v|mov|webm)$/i;
const AUDIO_EXT = /\.(mp3|m4a|m4b|aac|ogg|oga|opus|wav|flac)$/i;

export function guessKind(file) {
  if (IMAGE_TYPES.includes(file.type)) return 'Image';
  if (VIDEO_TYPES.includes(file.type) || VIDEO_EXT.test(file.name)) return 'Video';
  if (file.type.startsWith('audio/') || AUDIO_EXT.test(file.name)) return 'Audio';
  return 'File';
}

// Pixel size of a photo or video / length of a song or video, so the bubble can reserve its space before the bytes arrive.
// Values outside the server's accepted range are dropped (the server would reject the whole upload).
export function readMediaMeta(file, kind) {
  return new Promise((resolve) => {
    if (kind !== 'Image' && kind !== 'Audio' && kind !== 'Video') { resolve({}); return; }
    const url = URL.createObjectURL(file);
    const finish = (meta) => { clearTimeout(timer); URL.revokeObjectURL(url); resolve(meta); };
    const timer = setTimeout(() => finish({}), 4000);

    if (kind === 'Image') {
      const img = new Image();
      img.onload = () => {
        const { naturalWidth: w, naturalHeight: h } = img;
        finish(w > 0 && h > 0 && w <= 20000 && h <= 20000 ? { width: w, height: h } : {});
      };
      img.onerror = () => finish({});
      img.src = url;
    } else if (kind === 'Video') {
      const video = document.createElement('video');
      video.preload = 'metadata';
      video.onloadedmetadata = () => {
        const { videoWidth: w, videoHeight: h } = video;
        const d = Math.round(video.duration);
        finish({
          ...(w > 0 && h > 0 && w <= 20000 && h <= 20000 ? { width: w, height: h } : {}),
          ...(Number.isFinite(d) && d >= 0 && d <= 86400 ? { durationSeconds: d } : {}),
        });
      };
      video.onerror = () => finish({});
      video.src = url;
    } else {
      const audio = new Audio();
      audio.preload = 'metadata';
      audio.onloadedmetadata = () => {
        const d = Math.round(audio.duration);
        finish(Number.isFinite(d) && d >= 0 && d <= 86400 ? { durationSeconds: d } : {});
      };
      audio.onerror = () => finish({});
      audio.src = url;
    }
  });
}

// ---------- photos: authorized fetch, cached for the session ----------
const imageCache = new Map();   // api path -> Promise<objectUrl>
const MAX_CACHED_IMAGES = 80;

function trimCache() {
  while (imageCache.size > MAX_CACHED_IMAGES) {
    const [oldKey, oldPromise] = imageCache.entries().next().value;
    imageCache.delete(oldKey);
    oldPromise.then((url) => URL.revokeObjectURL(url)).catch(() => {});
  }
}

export function loadImage(path) {
  if (imageCache.has(path)) return imageCache.get(path);
  const promise = apiBlob(path).then((blob) => URL.createObjectURL(blob));
  promise.catch(() => imageCache.delete(path));
  imageCache.set(path, promise);
  trimCache();
  return promise;
}

// After an upload finishes, the local preview is reused as the photo of the new message (no flicker, no second download).
export function primeImage(path, objectUrl) {
  imageCache.set(path, Promise.resolve(objectUrl));
  trimCache();
}

export function clearAttachmentCache() {
  imageCache.forEach((p) => p.then((url) => URL.revokeObjectURL(url)).catch(() => {}));
  imageCache.clear();
  clearVoiceCache();
  try { localStorage.removeItem(DOWNLOADED_KEY); } catch { /* ignore */ }
}

// ---------- saving to the user's Downloads folder ----------
export function saveBlob(blob, fileName) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fileName || 'file';
  a.style.display = 'none';
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}

// Remember which files were saved, so the bubble shows the "done" state after a reload (like Telegram).
const DOWNLOADED_KEY = 'connectly.savedAttachments';
function readSaved() {
  try { return JSON.parse(localStorage.getItem(DOWNLOADED_KEY) ?? '[]'); } catch { return []; }
}
export const wasSaved = (id) => readSaved().includes(id);
export function markSaved(id) {
  try {
    const list = readSaved();
    if (!list.includes(id)) localStorage.setItem(DOWNLOADED_KEY, JSON.stringify([...list, id].slice(-500)));
  } catch { /* storage unavailable: the state just won't survive a reload */ }
}
