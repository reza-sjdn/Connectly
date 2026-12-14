export const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5080';
const STORAGE_KEY = 'connectly.auth';

export const tokenStore = {
  get() {
    try { return JSON.parse(localStorage.getItem(STORAGE_KEY)); } catch { return null; }
  },
  set(value) { localStorage.setItem(STORAGE_KEY, JSON.stringify(value)); },
  clear() { localStorage.removeItem(STORAGE_KEY); },
};

export class ApiError extends Error {
  constructor(status, problem) {
    super(problem?.detail || problem?.title || 'Request failed');
    this.status = status;
    this.errors = problem?.errors ?? null; // { field: [messages] }
  }
}

// Single-flight refresh: parallel 401s share one refresh call (refresh tokens rotate, so this matters).
let refreshing = null;
function refreshSession() {
  const session = tokenStore.get();
  if (!session?.refreshToken) return Promise.reject(new Error('No session'));

  refreshing ??= fetch(`${API_URL}/api/auth/refresh`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ refreshToken: session.refreshToken }),
  })
    .then(async (res) => {
      if (!res.ok) { tokenStore.clear(); throw new Error('Session expired'); }
      tokenStore.set(await res.json());
    })
    .finally(() => { refreshing = null; });

  return refreshing;
}

export async function api(path, { method = 'GET', body, auth = true, retry = true } = {}) {
  const headers = {};
  const isForm = body instanceof FormData;
  if (body !== undefined && !isForm) headers['Content-Type'] = 'application/json';

  const session = tokenStore.get();
  if (auth && session?.accessToken) headers.Authorization = `Bearer ${session.accessToken}`;

  const res = await fetch(`${API_URL}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : isForm ? body : JSON.stringify(body),
  });

  if (res.status === 401 && auth && retry && session?.refreshToken) {
    try { await refreshSession(); } catch { throw new ApiError(401, { detail: 'Session expired' }); }
    return api(path, { method, body, auth, retry: false });
  }

  if (res.status === 204) return null;
  const data = await res.json().catch(() => null);
  if (!res.ok) throw new ApiError(res.status, data);
  return data;
}

// Authorized download of a file as a Blob (chat attachments are private: <img src> / <a href> cannot send the JWT).
// onProgress(0..1) is called while the bytes arrive; pass an AbortSignal to cancel.
export async function apiBlob(path, { onProgress, signal, retry = true } = {}) {
  const session = tokenStore.get();
  const headers = {};
  if (session?.accessToken) headers.Authorization = `Bearer ${session.accessToken}`;

  const res = await fetch(`${API_URL}${path}`, { headers, signal });

  if (res.status === 401 && retry && session?.refreshToken) {
    try { await refreshSession(); } catch { throw new ApiError(401, { detail: 'Session expired' }); }
    return apiBlob(path, { onProgress, signal, retry: false });
  }
  if (!res.ok) throw new ApiError(res.status, await res.json().catch(() => null));

  const total = Number(res.headers.get('Content-Length')) || 0;
  const type = res.headers.get('Content-Type') || 'application/octet-stream';
  if (!res.body || !onProgress || !total) {
    const blob = await res.blob();
    onProgress?.(1);
    return blob;
  }

  const reader = res.body.getReader();
  const chunks = [];
  let received = 0;
  for (;;) {
    const { done, value } = await reader.read();
    if (done) break;
    chunks.push(value);
    received += value.length;
    onProgress(Math.min(1, received / total));
  }
  return new Blob(chunks, { type });
}

// Multipart upload with progress (fetch cannot report upload progress, XMLHttpRequest can).
export async function apiUpload(path, formData, { onProgress, signal, retry = true } = {}) {
  const token = await getAccessToken();

  const result = await new Promise((resolve, reject) => {
    const abort = () => reject(new DOMException('Aborted', 'AbortError'));
    if (signal?.aborted) { abort(); return; }

    const xhr = new XMLHttpRequest();
    xhr.open('POST', `${API_URL}${path}`);
    if (token) xhr.setRequestHeader('Authorization', `Bearer ${token}`);
    xhr.upload.onprogress = (e) => { if (e.lengthComputable) onProgress?.(e.loaded / e.total); };
    xhr.onload = () => {
      let data = null;
      try { data = JSON.parse(xhr.responseText); } catch { /* empty body */ }
      resolve({ status: xhr.status, data });
    };
    xhr.onerror = () => reject(new ApiError(0, { detail: 'Network error. Check your connection and try again.' }));
    xhr.onabort = abort;
    signal?.addEventListener('abort', () => xhr.abort(), { once: true });
    xhr.send(formData);
  });

  if (result.status === 401 && retry && tokenStore.get()?.refreshToken) {
    try { await refreshSession(); } catch { throw new ApiError(401, { detail: 'Session expired' }); }
    return apiUpload(path, formData, { onProgress, signal, retry: false });
  }
  if (result.status < 200 || result.status >= 300) {
    const problem = result.data ?? (result.status === 413 ? { detail: 'The file is too large (50 MB max).' } : null);
    throw new ApiError(result.status, problem);
  }
  return result.data;
}

export const mediaUrl = (relative) => (relative ? `${API_URL}${relative}` : null);

// Used by SignalR (accessTokenFactory): returns a valid access token, refreshing it first if it is about to expire.
export async function getAccessToken() {
  let session = tokenStore.get();
  if (!session) return '';
  const expiresAt = new Date(/[zZ]$/.test(session.accessTokenExpiresAtUtc) ? session.accessTokenExpiresAtUtc : `${session.accessTokenExpiresAtUtc}Z`).getTime();
  if (expiresAt - Date.now() < 30_000) {
    try { await refreshSession(); session = tokenStore.get(); } catch { return ''; }
  }
  return session?.accessToken ?? '';
}
