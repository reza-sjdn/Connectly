import { useCallback, useEffect, useRef, useState } from 'react';
import { apiUpload } from '../api/client.js';
import {
  MAX_FILES_PER_SEND, MAX_FILE_BYTES, formatBytes, guessKind, primeImage, readMediaMeta,
} from '../utils/attachments.js';
import { extensionForMime, primeVoice } from '../utils/voice.js';

let seq = 0;

function friendly(e) {
  if (e.errors) return Object.values(e.errors).flat().join(' ');
  if (e.status === 403) return 'You can no longer send files here.';
  return e.message || 'Upload failed.';
}

/**
 * Everything the two chat screens need to send files, so ChatThread and GroupChat only wire it up:
 *   pick / drop / paste  ->  dialog (caption, "send as file")  ->  one upload per file, in order, with progress
 *
 * @param endpoint  POST url, e.g. /api/chat/with/{userId}/attachments or /api/groups/{groupId}/attachments
 * @param pathFor   (message) => the message's attachment url (used to reuse the local preview as the sent photo)
 * @param onSent    (message) => void   the server's message, add it to the thread
 * @param onQueued  () => void          called when uploads are queued (scroll to bottom)
 * @param replyToId id of the message being replied to (or undefined). The first queued file becomes the reply.
 */
export function useAttachmentFlow({ endpoint, pathFor, onSent, onQueued, replyToId }) {
  const [draft, setDraft] = useState(null);       // File[] waiting in the dialog
  const [pending, setPending] = useState([]);     // uploads in progress / failed (shown as bubbles)
  const [notice, setNotice] = useState('');
  const [dragging, setDragging] = useState(false);

  const live = useRef({ endpoint, pathFor, onSent, onQueued, replyToId });
  live.current = { endpoint, pathFor, onSent, onQueued, replyToId };

  const jobs = useRef(new Map());                 // id -> { file, ctrl, ... } (not state: not for rendering)
  const queue = useRef(Promise.resolve());        // uploads run one after another, so messages keep their order
  const mounted = useRef(true);
  const dragDepth = useRef(0);

  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; };    // uploads keep running when you switch chats; they just stop updating this screen
  }, []);

  const patch = useCallback((id, changes) => {
    if (mounted.current) setPending((list) => list.map((p) => (p.id === id ? { ...p, ...changes } : p)));
  }, []);

  const discard = useCallback((id) => {
    const job = jobs.current.get(id);
    if (job?.localUrl) URL.revokeObjectURL(job.localUrl);
    jobs.current.delete(id);
    if (mounted.current) setPending((list) => list.filter((p) => p.id !== id));
  }, []);

  const run = useCallback(async (id) => {
    const job = jobs.current.get(id);
    if (!job || job.cancelled) return;

    const ctrl = new AbortController();
    job.ctrl = ctrl;
    patch(id, { status: 'uploading', progress: 0, error: '' });

    try {
      if (!job.meta) {
        job.meta = await readMediaMeta(job.file, job.kind);
        patch(id, job.meta);
      }
      if (job.cancelled) { discard(id); return; }

      const form = new FormData();
      form.append('file', job.file, job.file.name);
      if (job.caption) form.append('caption', job.caption);
      if (job.meta.width) form.append('width', String(job.meta.width));
      if (job.meta.height) form.append('height', String(job.meta.height));
      if (job.meta.durationSeconds !== undefined) form.append('durationSeconds', String(job.meta.durationSeconds));
      if (job.asFile) form.append('asFile', 'true');
      if (job.replyToId) form.append('replyToMessageId', job.replyToId);
      if (job.voice) {
        form.append('asVoice', 'true');
        if (job.waveform) form.append('waveform', job.waveform);
      }

      let last = 0;
      const message = await apiUpload(job.endpoint, form, {
        signal: ctrl.signal,
        onProgress: (p) => { if (p - last >= 0.01 || p === 1) { last = p; patch(id, { progress: p }); } },   // not 50 re-renders a second
      });

      // The server decided the real kind. A photo reuses the local preview, everything else frees it.
      if (job.localUrl) {
        if (message.attachment?.kind === 'Image') primeImage(job.pathFor(message), job.localUrl);
        else URL.revokeObjectURL(job.localUrl);
      }
      // The sender's own voice message plays straight from memory (no download of what was just uploaded).
      if (job.voice && message.attachment?.kind === 'Voice') primeVoice(job.pathFor(message), job.file);
      jobs.current.delete(id);
      if (mounted.current) {
        setPending((list) => list.filter((p) => p.id !== id));
        job.onSent(message);
      }
    } catch (e) {
      if (e.name === 'AbortError') discard(id);
      else patch(id, { status: 'failed', error: friendly(e) });
    }
  }, [patch, discard]);

  const enqueue = useCallback((id) => { queue.current = queue.current.then(() => run(id)); }, [run]);

  const openDraft = useCallback((fileList) => {
    const all = Array.from(fileList ?? []);
    if (all.length === 0) return;

    const problems = [];
    const ok = all.filter((f) => {
      if (f.size === 0) { problems.push(`"${f.name}" is empty (or a folder) and was skipped.`); return false; }
      if (f.size > MAX_FILE_BYTES) { problems.push(`"${f.name}" is ${formatBytes(f.size)}; the limit is ${formatBytes(MAX_FILE_BYTES)}.`); return false; }
      return true;
    });
    if (ok.length > MAX_FILES_PER_SEND) problems.push(`Only the first ${MAX_FILES_PER_SEND} files were kept.`);

    setNotice(problems.join(' '));
    if (ok.length > 0) setDraft(ok.slice(0, MAX_FILES_PER_SEND));
  }, []);

  const closeDraft = useCallback(() => setDraft(null), []);

  const sendDraft = useCallback((files, caption, asFile) => {
    setDraft(null);
    const cfg = live.current;
    cfg.onQueued?.();

    files.forEach((file, i) => {
      const id = `upload-${++seq}`;
      const kind = asFile ? 'File' : guessKind(file);
      const localUrl = kind === 'Image' ? URL.createObjectURL(file) : null;
      const text = i === 0 ? caption.trim() : '';   // the caption goes with the first file
      jobs.current.set(id, {
        id, file, kind, asFile, caption: text, localUrl, cancelled: false,
        replyToId: i === 0 ? cfg.replyToId : undefined,   // like the caption: only the first file quotes the message
        endpoint: cfg.endpoint, pathFor: cfg.pathFor, onSent: cfg.onSent,
      });
      setPending((list) => [...list, { id, kind, fileName: file.name, size: file.size, caption: text, localUrl, progress: 0, status: 'queued', error: '' }]);
      enqueue(id);
    });
  }, [enqueue]);

  // A finished recording from useVoiceRecorder: no dialog, it goes out at once (still queued behind earlier uploads, so order is kept).
  const sendVoice = useCallback(({ blob, durationSeconds, waveform, mimeType }) => {
    const cfg = live.current;
    cfg.onQueued?.();
    const id = `upload-${++seq}`;
    const file = new File([blob], `voice${extensionForMime(mimeType)}`, { type: mimeType });
    jobs.current.set(id, {
      id, file, kind: 'Voice', voice: true, waveform, caption: '', localUrl: null, cancelled: false,
      replyToId: cfg.replyToId,
      meta: { durationSeconds },                      // measured while recording: the file itself has no reliable length
      endpoint: cfg.endpoint, pathFor: cfg.pathFor, onSent: cfg.onSent,
    });
    setPending((list) => [...list, {
      id, kind: 'Voice', fileName: file.name, size: file.size, caption: '', durationSeconds, waveform,
      localUrl: null, progress: 0, status: 'queued', error: '',
    }]);
    enqueue(id);
  }, [enqueue]);

  const cancel = useCallback((id) => {
    const job = jobs.current.get(id);
    if (!job) return;
    job.cancelled = true;
    if (job.ctrl) job.ctrl.abort(); else discard(id);   // not started yet: just drop it
  }, [discard]);

  const retry = useCallback((id) => {
    const job = jobs.current.get(id);
    if (!job) return;
    job.cancelled = false;
    patch(id, { status: 'queued', progress: 0, error: '' });
    enqueue(id);
  }, [patch, enqueue]);

  // ---- drag & drop and paste (a screenshot from the clipboard becomes a photo) ----
  const hasFiles = (e) => Array.from(e.dataTransfer?.types ?? []).includes('Files');
  const dropProps = {
    onDragEnter: (e) => { if (!hasFiles(e)) return; e.preventDefault(); dragDepth.current += 1; setDragging(true); },
    onDragOver: (e) => { if (hasFiles(e)) e.preventDefault(); },
    onDragLeave: (e) => {
      if (!hasFiles(e)) return;
      dragDepth.current = Math.max(0, dragDepth.current - 1);
      if (dragDepth.current === 0) setDragging(false);
    },
    onDrop: (e) => {
      if (!hasFiles(e)) return;
      e.preventDefault();
      dragDepth.current = 0;
      setDragging(false);
      openDraft(e.dataTransfer.files);
    },
  };

  const onPaste = useCallback((e) => {
    const files = Array.from(e.clipboardData?.files ?? []);
    if (files.length > 0) { e.preventDefault(); openDraft(files); }
  }, [openDraft]);

  return {
    draft, pending, notice, dragging, dropProps, onPaste,
    openDraft, closeDraft, sendDraft, sendVoice, cancel, retry,
    dismiss: discard,
    clearNotice: () => setNotice(''),
  };
}
