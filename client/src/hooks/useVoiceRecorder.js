import { useCallback, useEffect, useRef, useState } from 'react';
import {
  MAX_VOICE_SECONDS, MIN_VOICE_SECONDS, buildWaveform, canRecordVoice, encodeWaveform, pickRecorderMime,
} from '../utils/voice.js';

const METER_MS = 80;     // loudness sampled ~12 times a second (live bars + the waveform of the sent message)
const LIVE_BARS = 40;

function micMessage(e) {
  if (!window.isSecureContext) return 'Voice messages need a secure (HTTPS) connection.';
  if (e?.name === 'NotAllowedError' || e?.name === 'SecurityError') return 'Microphone access is blocked. Allow it in your browser\'s site settings and try again.';
  if (e?.name === 'NotFoundError' || e?.name === 'OverconstrainedError') return 'No microphone was found.';
  if (e?.name === 'NotReadableError') return 'The microphone is being used by another app.';
  return 'Could not start recording.';
}

/**
 * Click the mic -> recording starts -> send (or discard).
 *
 *   onRecorded({ blob, durationSeconds, waveform, mimeType })   the finished recording, ready to upload
 *   onError(message)                                             called with '' when a new recording starts (clears the old message)
 *
 * returns { supported, status: 'idle' | 'starting' | 'recording', seconds, live, start, send, cancel }
 */
export function useVoiceRecorder({ onRecorded, onError }) {
  const [status, setStatus] = useState('idle');
  const [seconds, setSeconds] = useState(0);
  const [live, setLive] = useState([]);

  const cb = useRef({ onRecorded, onError });
  cb.current = { onRecorded, onError };

  const session = useRef(null);      // everything about the recording in progress (not state: not for rendering)
  const mounted = useRef(true);

  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
      const s = session.current;          // leaving the chat while recording: throw the recording away, release the microphone
      if (s) { s.cancelled = true; if (s.recorder?.state === 'recording') s.recorder.stop(); else release(s); }
    };
  }, []);

  function release(s) {
    clearInterval(s.timer);
    clearInterval(s.meter);
    s.stream?.getTracks().forEach((t) => t.stop());   // turns the browser's "recording" indicator off
    s.ctx?.close().catch(() => {});
    if (session.current === s) session.current = null;
  }

  const finish = useCallback((keep) => {
    const s = session.current;
    if (!s || !s.recorder || s.stopping) return;
    s.stopping = true;
    s.cancelled = !keep;
    s.durationMs = Date.now() - s.startedAt;
    if (s.recorder.state === 'recording') s.recorder.stop();   // onstop does the rest
    else { release(s); if (mounted.current) { setStatus('idle'); setSeconds(0); setLive([]); } }
  }, []);

  const start = useCallback(async () => {
    if (session.current) return;
    const s = { stopping: false, cancelled: false, levels: [] };
    session.current = s;                // claimed at once, so a double click cannot start two recordings
    cb.current.onError?.('');
    setStatus('starting');

    const fail = (message) => {
      release(s);
      if (mounted.current) { setStatus('idle'); cb.current.onError?.(message); }
    };

    if (!navigator.mediaDevices?.getUserMedia) { fail(micMessage()); return; }

    try {
      s.stream = await navigator.mediaDevices.getUserMedia({
        audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true },
      });
    } catch (e) { fail(micMessage(e)); return; }

    if (!mounted.current || s.cancelled) { release(s); return; }   // left the chat while the permission prompt was open

    try {
      const mime = pickRecorderMime();
      s.recorder = new MediaRecorder(s.stream, mime ? { mimeType: mime, audioBitsPerSecond: 32000 } : undefined);
    } catch { fail('Your browser cannot record audio.'); return; }

    const chunks = [];
    s.recorder.ondataavailable = (e) => { if (e.data?.size > 0) chunks.push(e.data); };
    s.recorder.onstop = () => {
      const { cancelled, levels, durationMs } = s;
      const type = s.recorder.mimeType || 'audio/webm';
      release(s);
      if (!mounted.current) return;
      setStatus('idle'); setSeconds(0); setLive([]);
      if (cancelled || chunks.length === 0) return;

      const durationSeconds = Math.round(durationMs / 1000);
      if (durationSeconds < MIN_VOICE_SECONDS) { cb.current.onError?.('Voice message is too short. Press the microphone and keep talking.'); return; }
      cb.current.onRecorded?.({
        blob: new Blob(chunks, { type }),
        durationSeconds,
        waveform: encodeWaveform(buildWaveform(levels)),
        mimeType: type,
      });
    };
    s.recorder.onerror = () => fail('Recording failed.');

    // Loudness meter: drives the live bars and becomes the waveform of the message. Not essential, so any failure is ignored.
    try {
      const AC = window.AudioContext || window.webkitAudioContext;
      s.ctx = new AC();
      const analyser = s.ctx.createAnalyser();
      analyser.fftSize = 512;
      s.ctx.createMediaStreamSource(s.stream).connect(analyser);
      const buf = new Uint8Array(analyser.fftSize);
      s.meter = setInterval(() => {
        analyser.getByteTimeDomainData(buf);
        let sum = 0;
        for (let i = 0; i < buf.length; i += 1) { const d = (buf[i] - 128) / 128; sum += d * d; }
        const level = Math.min(1, Math.sqrt(sum / buf.length) * 4);
        s.levels.push(level);
        if (mounted.current) setLive((prev) => [...prev.slice(-(LIVE_BARS - 1)), level]);
      }, METER_MS);
    } catch { /* recording works without the meter */ }

    s.startedAt = Date.now();
    s.recorder.start(250);
    setStatus('recording');
    setSeconds(0);
    s.timer = setInterval(() => {
      const elapsed = Math.floor((Date.now() - s.startedAt) / 1000);
      if (mounted.current) setSeconds(elapsed);
      if (elapsed >= MAX_VOICE_SECONDS) finish(true);   // time is up: send what we have
    }, 250);
  }, [finish]);

  return {
    supported: canRecordVoice(),
    status, seconds, live,
    start,
    send: useCallback(() => finish(true), [finish]),
    cancel: useCallback(() => finish(false), [finish]),
  };
}
