import { MicIcon, SendIcon, TrashIcon } from './Icons.jsx';
import { formatDuration } from '../utils/attachments.js';

const LIVE_BARS = 40;

/** The microphone that takes the place of "Send" while the message box is empty (like Telegram). */
export function VoiceMicButton({ recorder }) {
  return (
    <button type="button" className="voice-mic" onClick={recorder.start} disabled={recorder.status === 'starting'}
            aria-label="Record a voice message" title="Record a voice message">
      <MicIcon />
    </button>
  );
}

/** Replaces the whole message box while recording: [discard]  ● 0:07  ▂▃▅▇▅▃  [send] */
export function VoiceRecordingBar({ recorder }) {
  const { live, seconds } = recorder;
  const bars = Array.from({ length: LIVE_BARS }, (_, i) => live[live.length - LIVE_BARS + i] ?? 0);

  return (
    <div className="voice-recording" role="group" aria-label="Recording a voice message">
      <button type="button" className="voice-cancel" onClick={recorder.cancel} aria-label="Discard recording" title="Discard">
        <TrashIcon />
      </button>
      <span className="voice-rec-dot" aria-hidden="true" />
      <span className="voice-rec-time" aria-live="off">{formatDuration(seconds)}</span>
      <div className="voice-live" aria-hidden="true">
        {bars.map((v, i) => <span key={i} style={{ height: `${4 + v * 24}px` }} />)}
      </div>
      <button type="button" className="voice-send" onClick={recorder.send} aria-label="Send voice message" title="Send">
        <SendIcon />
      </button>
    </div>
  );
}
