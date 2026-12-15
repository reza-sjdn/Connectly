import { useEffect, useMemo, useRef, useState } from 'react';
import { apiBlob } from '../api/client.js';
import { useDownload } from '../hooks/useDownload.js';
import {
  baseName, fileExtension, formatBytes, formatDuration, loadImage, markSaved, saveBlob,
} from '../utils/attachments.js';
import { barsFor, primedVoice } from '../utils/voice.js';
import {
  CloseIcon, DownloadIcon, FileIcon, PauseIcon, PlayIcon, ProgressRing, RetryIcon, VideoIcon,
} from './Icons.jsx';
import ImageViewer from './ImageViewer.jsx';

/* =====================================================================================
   Telegram-style bubbles for photos, songs and files.
   <AttachmentBubble> is what a received/sent message renders; the small *View parts are
   also used by <PendingUploads> so a file that is still uploading looks the same.
   ===================================================================================== */

export const ratioOf = (w, h) => (w > 0 && h > 0 ? Math.min(2, Math.max(0.75, w / h)) : 4 / 3);

/** The round button: download arrow / progress ring with a cross / done icon / retry. */
export function RoundButton({ status, progress = 0, idle, done, onClick, label }) {
  let icon = idle;
  if (status === 'loading') icon = <CloseIcon size={18} />;
  else if (status === 'failed') icon = <RetryIcon />;
  else if (status === 'done') icon = done ?? idle;

  return (
    <button type="button" className={`attach-btn ${status}`} onClick={onClick} aria-label={label} title={label}>
      {status === 'loading' && <ProgressRing progress={progress} />}
      {icon}
    </button>
  );
}

const labelFor = (status) => ({ idle: 'Save to Downloads', loading: 'Cancel', done: 'Save again', failed: 'Retry' }[status]);

/** A generic file row: [button] name / size. */
export function FileView({ name, size, status, progress, icon, onClick, note }) {
  const ext = fileExtension(name);
  const sub = status === 'loading'
    ? `${formatBytes(size * progress)} / ${formatBytes(size)}`
    : [formatBytes(size), ext].filter(Boolean).join(' · ');

  return (
    <div className="attach-file">
      <RoundButton status={status} progress={progress} idle={icon ?? <DownloadIcon />} done={<FileIcon />}
                   onClick={onClick} label={labelFor(status)} />
      <div className="attach-meta">
        <span className="attach-name" title={name}>{name}</span>
        <span className="attach-sub">{note ?? sub}</span>
      </div>
    </div>
  );
}

const Caption = ({ text }) => (text ? <div className="attach-caption">{text}</div> : null);

/* ---------------- file ---------------- */
function FileAttachment({ message, a, path, title }) {
  const dl = useDownload({ path, fileName: a.fileName, id: message.id });
  const status = dl.status === 'error' ? 'idle' : dl.status;

  return (
    <div className="bubble attach attach-file-bubble" title={title}>
      <FileView name={a.fileName} size={a.sizeBytes} status={status} progress={dl.progress}
                onClick={dl.status === 'loading' ? dl.cancel : dl.start} />
      {dl.status === 'error' && <div className="attach-error">{dl.error}</div>}
      <Caption text={message.content} />
    </div>
  );
}

/* ---------------- photo ---------------- */
function ImageAttachment({ message, a, path, title }) {
  const [src, setSrc] = useState(null);
  const [failed, setFailed] = useState(false);
  const [open, setOpen] = useState(false);

  useEffect(() => {
    let cancelled = false;
    setSrc(null);
    setFailed(false);
    loadImage(path).then((url) => { if (!cancelled) setSrc(url); }).catch(() => { if (!cancelled) setFailed(true); });
    return () => { cancelled = true; };
  }, [path]);

  return (
    <div className={`bubble attach-image ${message.content ? 'has-caption' : ''}`} title={title}>
      <button type="button" className="attach-image-box" style={{ aspectRatio: ratioOf(a.width, a.height) }}
              onClick={() => src && setOpen(true)} aria-label="Open photo">
        {src && <img src={src} alt={a.fileName} draggable={false} />}
        {!src && !failed && <span className="attach-image-skeleton" />}
        {failed && <span className="attach-image-fail">Photo unavailable</span>}
      </button>
      <Caption text={message.content} />
      {open && <ImageViewer src={src} fileName={a.fileName} sizeBytes={a.sizeBytes} onClose={() => setOpen(false)} />}
    </div>
  );
}

/* ---------------- music ---------------- */
let activeAudio = null;   // only one song plays at a time

function AudioAttachment({ message, a, path, title }) {
  const [src, setSrc] = useState(null);
  const [loading, setLoading] = useState(false);
  const [progress, setProgress] = useState(0);
  const [playing, setPlaying] = useState(false);
  const [current, setCurrent] = useState(0);
  const [duration, setDuration] = useState(a.durationSeconds ?? 0);
  const [error, setError] = useState('');

  const audioRef = useRef(null);
  const blobRef = useRef(null);
  const ctrlRef = useRef(null);
  const wantPlay = useRef(false);
  const mounted = useRef(true);
  const dl = useDownload({ path, fileName: a.fileName, id: message.id });

  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; ctrlRef.current?.abort(); };
  }, []);

  // When the bubble goes away: stop the song if it is the one playing and free the memory.
  useEffect(() => {
    if (!src) return undefined;
    return () => {
      if (activeAudio && activeAudio.src === src) { activeAudio.pause(); activeAudio = null; }
      URL.revokeObjectURL(src);
    };
  }, [src]);

  function play(el) {
    if (!el) return;
    if (activeAudio && activeAudio !== el) activeAudio.pause();
    activeAudio = el;
    el.play().catch(() => setError('Your browser cannot play this format. You can still save it.'));
  }

  // The song is downloaded on the first press of play (not for every song in the history), then starts by itself.
  useEffect(() => {
    if (src && wantPlay.current) { wantPlay.current = false; play(audioRef.current); }
  }, [src]);   // eslint-disable-line react-hooks/exhaustive-deps

  async function load() {
    const ctrl = new AbortController();
    ctrlRef.current = ctrl;
    setLoading(true);
    setProgress(0);
    setError('');
    try {
      const blob = await apiBlob(path, { signal: ctrl.signal, onProgress: (p) => mounted.current && setProgress(p) });
      if (!mounted.current) return;
      blobRef.current = blob;
      wantPlay.current = true;
      setSrc(URL.createObjectURL(blob));
    } catch (e) {
      if (mounted.current && e.name !== 'AbortError') setError(e.message || 'Could not load the song.');
    } finally {
      if (mounted.current) setLoading(false);
    }
  }

  function toggle() {
    if (loading) { ctrlRef.current?.abort(); return; }
    if (!src) { load(); return; }
    const el = audioRef.current;
    if (!el) return;
    if (el.paused) play(el); else el.pause();
  }

  function seek(e) {
    const t = Number(e.target.value);
    if (audioRef.current) audioRef.current.currentTime = t;
    setCurrent(t);
  }

  function save() {
    if (blobRef.current) { saveBlob(blobRef.current, a.fileName); markSaved(message.id); }   // already in memory
    else if (dl.status === 'loading') dl.cancel();
    else dl.start();
  }

  const sub = loading
    ? `${formatBytes(a.sizeBytes * progress)} / ${formatBytes(a.sizeBytes)}`
    : src
      ? `${formatDuration(current)} / ${formatDuration(duration)}`
      : [duration ? formatDuration(duration) : '', formatBytes(a.sizeBytes)].filter(Boolean).join(' · ');

  return (
    <div className="bubble attach attach-audio-bubble" title={title}>
      <div className="attach-audio">
        <RoundButton status={loading ? 'loading' : 'idle'} progress={progress}
                     idle={playing ? <PauseIcon /> : <PlayIcon />} onClick={toggle}
                     label={loading ? 'Cancel' : playing ? 'Pause' : 'Play'} />
        <div className="attach-meta grow">
          <span className="attach-name" title={a.fileName}>{baseName(a.fileName)}</span>
          <input type="range" className="attach-seek" min="0" max={duration || 1} step="0.1"
                 value={Math.min(current, duration || 1)} disabled={!src || !duration} onChange={seek} aria-label="Seek" />
          <span className="attach-sub">{sub}</span>
        </div>
        <button type="button" className="attach-save" onClick={save}
                aria-label={dl.status === 'loading' ? 'Cancel' : 'Save to Downloads'}
                title={dl.status === 'loading' ? 'Cancel' : 'Save to Downloads'}>
          {dl.status === 'loading' ? <><ProgressRing progress={dl.progress} size={32} /><CloseIcon size={14} /></> : <DownloadIcon size={18} />}
        </button>
      </div>
      {(error || dl.status === 'error') && <div className="attach-error">{error || dl.error}</div>}
      <Caption text={message.content} />
      {src && (
        <audio ref={audioRef} src={src} preload="metadata"
               onPlay={() => setPlaying(true)} onPause={() => setPlaying(false)}
               onEnded={() => { setPlaying(false); setCurrent(0); }}
               onTimeUpdate={(e) => setCurrent(e.target.currentTime)}
               onLoadedMetadata={(e) => { const d = e.target.duration; if (Number.isFinite(d) && d > 0) setDuration(d); }}
               onError={() => setError('Your browser cannot play this format. You can still save it.')} />
      )}
    </div>
  );
}

/* ---------------- voice message ---------------- */
const SPEEDS = [1, 1.5, 2];

/** The bars of a voice message. ratio (0..1) is how much has been played; onSeek(ratio) makes it clickable / draggable. */
export function VoiceWave({ bars, ratio = 0, onSeek }) {
  function seek(e) {
    const rect = e.currentTarget.getBoundingClientRect();
    if (rect.width > 0) onSeek(Math.min(1, Math.max(0, (e.clientX - rect.left) / rect.width)));
  }
  return (
    <div className={`voice-wave ${onSeek ? '' : 'static'}`}
         onPointerDown={onSeek ? (e) => { e.currentTarget.setPointerCapture?.(e.pointerId); seek(e); } : undefined}
         onPointerMove={onSeek ? (e) => { if (e.buttons === 1) seek(e); } : undefined}>
      {bars.map((v, i) => (
        <span key={i} className={(i + 0.5) / bars.length <= ratio ? 'on' : ''} style={{ height: `${14 + v * 86}%` }} />
      ))}
    </div>
  );
}

function VoiceAttachment({ message, a, path, title }) {
  const [src, setSrc] = useState(null);
  const [ready, setReady] = useState(false);      // metadata known (and, for recorder files, the length measured)
  const [loading, setLoading] = useState(false);
  const [progress, setProgress] = useState(0);
  const [playing, setPlaying] = useState(false);
  const [current, setCurrent] = useState(0);
  const [duration, setDuration] = useState(a.durationSeconds ?? 0);
  const [rate, setRate] = useState(1);
  const [error, setError] = useState('');

  const audioRef = useRef(null);
  const blobRef = useRef(null);
  const ctrlRef = useRef(null);
  const wantPlay = useRef(false);
  const mounted = useRef(true);
  const dl = useDownload({ path, fileName: a.fileName, id: message.id });
  const bars = useMemo(() => barsFor(a.waveform, message.id), [a.waveform, message.id]);

  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; ctrlRef.current?.abort(); };
  }, []);

  // The sender's own message is still in memory: no download needed.
  useEffect(() => {
    const blob = primedVoice(path);
    if (blob) { blobRef.current = blob; setSrc(URL.createObjectURL(blob)); }
  }, [path]);

  useEffect(() => {
    if (!src) return undefined;
    return () => {
      if (activeAudio && activeAudio.src === src) { activeAudio.pause(); activeAudio = null; }
      URL.revokeObjectURL(src);
    };
  }, [src]);

  function play(el) {
    if (!el) return;
    if (activeAudio && activeAudio !== el) activeAudio.pause();
    activeAudio = el;
    el.playbackRate = rate;
    el.play().catch(() => setError('Your browser cannot play this recording. You can still save it.'));
  }

  useEffect(() => {
    if (ready && wantPlay.current) { wantPlay.current = false; play(audioRef.current); }
  }, [ready]);   // eslint-disable-line react-hooks/exhaustive-deps

  // Smooth progress while playing (the audio element's own timeupdate only fires a few times a second).
  useEffect(() => {
    if (!playing) return undefined;
    let raf;
    const tick = () => { if (audioRef.current) setCurrent(audioRef.current.currentTime); raf = requestAnimationFrame(tick); };
    raf = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(raf);
  }, [playing]);

  async function load() {
    const ctrl = new AbortController();
    ctrlRef.current = ctrl;
    setLoading(true);
    setProgress(0);
    setError('');
    try {
      const blob = await apiBlob(path, { signal: ctrl.signal, onProgress: (p) => mounted.current && setProgress(p) });
      if (!mounted.current) return;
      blobRef.current = blob;
      wantPlay.current = true;
      setSrc(URL.createObjectURL(blob));
    } catch (e) {
      if (mounted.current && e.name !== 'AbortError') setError(e.message || 'Could not load the voice message.');
    } finally {
      if (mounted.current) setLoading(false);
    }
  }

  // Chrome's recordings (WebM) have no length in their header, so the browser reports Infinity and cannot seek.
  // Jumping to the far end makes it measure the file; then we go back to the start. Our stored length is used for display anyway.
  function onMetadata(e) {
    const el = e.target;
    if (el.duration === Infinity) {
      const fallback = setTimeout(() => setReady(true), 1500);
      const back = () => {
        el.removeEventListener('timeupdate', back);
        clearTimeout(fallback);
        el.currentTime = 0;
        if (Number.isFinite(el.duration) && el.duration > 0) setDuration(el.duration);
        setReady(true);
      };
      el.addEventListener('timeupdate', back);
      el.currentTime = 1e101;
    } else {
      if (Number.isFinite(el.duration) && el.duration > 0) setDuration(el.duration);
      setReady(true);
    }
  }

  function toggle() {
    if (loading) { ctrlRef.current?.abort(); return; }
    if (!src) { load(); return; }
    if (!ready) { wantPlay.current = true; return; }
    const el = audioRef.current;
    if (!el) return;
    if (el.paused) play(el); else el.pause();
  }

  function seekTo(r) {
    const el = audioRef.current;
    if (!el || !ready || !duration) return;
    const t = r * duration;
    el.currentTime = t;
    setCurrent(t);
  }

  function nextSpeed() {
    const next = SPEEDS[(SPEEDS.indexOf(rate) + 1) % SPEEDS.length];
    setRate(next);
    if (audioRef.current) audioRef.current.playbackRate = next;
  }

  function save() {
    if (blobRef.current) { saveBlob(blobRef.current, a.fileName); markSaved(message.id); }
    else if (dl.status === 'loading') dl.cancel();
    else dl.start();
  }

  const ratio = duration > 0 ? Math.min(1, current / duration) : 0;
  const started = playing || current > 0;
  const time = loading
    ? `${formatBytes(a.sizeBytes * progress)} / ${formatBytes(a.sizeBytes)}`
    : started ? formatDuration(current) : formatDuration(duration);

  return (
    <div className="bubble attach attach-voice-bubble" title={title}>
      <div className="voice">
        <RoundButton status={loading ? 'loading' : 'idle'} progress={progress}
                     idle={playing ? <PauseIcon /> : <PlayIcon />} onClick={toggle}
                     label={loading ? 'Cancel' : playing ? 'Pause' : 'Play'} />
        <div className="voice-main">
          <VoiceWave bars={bars} ratio={ratio} onSeek={ready ? seekTo : undefined} />
          <div className="voice-info">
            <span>{time}</span>
            {src && <button type="button" className="voice-speed" onClick={nextSpeed} aria-label="Playback speed" title="Playback speed">{rate}×</button>}
          </div>
        </div>
        <button type="button" className="attach-save" onClick={save}
                aria-label={dl.status === 'loading' ? 'Cancel' : 'Save to Downloads'}
                title={dl.status === 'loading' ? 'Cancel' : 'Save to Downloads'}>
          {dl.status === 'loading' ? <><ProgressRing progress={dl.progress} size={32} /><CloseIcon size={14} /></> : <DownloadIcon size={18} />}
        </button>
      </div>
      {(error || dl.status === 'error') && <div className="attach-error">{error || dl.error}</div>}
      {src && (
        <audio ref={audioRef} src={src} preload="metadata"
               onPlay={() => setPlaying(true)} onPause={() => setPlaying(false)}
               onEnded={() => { setPlaying(false); setCurrent(0); }}
               onLoadedMetadata={onMetadata}
               onError={() => setError('Your browser cannot play this recording. You can still save it.')} />
      )}
    </div>
  );
}

/* ---------------- video ---------------- */
const AUTO_LOAD_BYTES = 5 * 1024 * 1024;   // small clips load by themselves so the first frame is the preview

function VideoAttachment({ message, a, path, title }) {
  const [src, setSrc] = useState(null);
  const [loading, setLoading] = useState(false);
  const [progress, setProgress] = useState(0);
  const [autoplay, setAutoplay] = useState(false);
  const [error, setError] = useState('');
  const blobRef = useRef(null);
  const ctrlRef = useRef(null);
  const mounted = useRef(true);
  const dl = useDownload({ path, fileName: a.fileName, id: message.id });

  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; ctrlRef.current?.abort(); };
  }, []);

  useEffect(() => {
    if (!src) return undefined;
    return () => URL.revokeObjectURL(src);
  }, [src]);

  async function load(play) {
    const ctrl = new AbortController();
    ctrlRef.current = ctrl;
    setLoading(true);
    setProgress(0);
    setError('');
    try {
      const blob = await apiBlob(path, { signal: ctrl.signal, onProgress: (p) => mounted.current && setProgress(p) });
      if (!mounted.current) return;
      blobRef.current = blob;
      setAutoplay(play);
      setSrc(URL.createObjectURL(blob));
    } catch (e) {
      if (mounted.current && e.name !== 'AbortError') setError(e.message || 'Could not load the video.');
    } finally {
      if (mounted.current) setLoading(false);
    }
  }

  useEffect(() => {
    if (a.sizeBytes <= AUTO_LOAD_BYTES) load(false);
  }, [path]);   // eslint-disable-line react-hooks/exhaustive-deps

  function save() {
    if (blobRef.current) { saveBlob(blobRef.current, a.fileName); markSaved(message.id); }
    else if (dl.status === 'loading') dl.cancel();
    else dl.start();
  }

  const chip = [a.durationSeconds ? formatDuration(a.durationSeconds) : '', formatBytes(a.sizeBytes)].filter(Boolean).join(' · ');

  return (
    <div className={`bubble attach-image ${message.content ? 'has-caption' : ''}`} title={title}>
      <div className="attach-image-box attach-video-box" style={{ aspectRatio: ratioOf(a.width, a.height) }}>
        {src ? (
          <video src={src} controls playsInline preload="metadata" autoPlay={autoplay}
                 onPlay={(e) => document.querySelectorAll('audio, video').forEach((m) => { if (m !== e.target) m.pause(); })}
                 onError={() => setError('Your browser cannot play this format. You can still save it.')} />
        ) : (
          <div className="attach-video-cover">
            <RoundButton status={loading ? 'loading' : 'idle'} progress={progress} idle={<PlayIcon />}
                         onClick={() => (loading ? ctrlRef.current?.abort() : load(true))}
                         label={loading ? 'Cancel' : 'Play'} />
            <span className="attach-video-chip">{loading ? `${formatBytes(a.sizeBytes * progress)} / ${formatBytes(a.sizeBytes)}` : chip}</span>
          </div>
        )}
        <button type="button" className="attach-video-save" onClick={save}
                aria-label={dl.status === 'loading' ? 'Cancel' : 'Save to Downloads'} title={dl.status === 'loading' ? 'Cancel' : 'Save to Downloads'}>
          {dl.status === 'loading' ? <><ProgressRing progress={dl.progress} size={32} /><CloseIcon size={14} /></> : <DownloadIcon size={18} />}
        </button>
      </div>
      {(error || dl.status === 'error') && <div className="attach-error">{error || dl.error}</div>}
      <Caption text={message.content} />
    </div>
  );
}

/**
 * The bubble of a chat message that carries a file.
 *   message  needs id, content (the caption) and attachment { kind, fileName, sizeBytes, width, height, durationSeconds }
 *   path     the message's authorized download url on the API (private chat or group chat)
 */
export default function AttachmentBubble({ message, path, title }) {
  const a = message.attachment;
  if (a.kind === 'Image') return <ImageAttachment message={message} a={a} path={path} title={title} />;
  if (a.kind === 'Video') return <VideoAttachment message={message} a={a} path={path} title={title} />;
  if (a.kind === 'Voice') return <VoiceAttachment message={message} a={a} path={path} title={title} />;
  if (a.kind === 'Audio') return <AudioAttachment message={message} a={a} path={path} title={title} />;
  return <FileAttachment message={message} a={a} path={path} title={title} />;
}
