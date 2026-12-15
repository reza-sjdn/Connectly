import { MusicIcon, PlayIcon, VideoIcon } from './Icons.jsx';
import { FileView, RoundButton, VoiceWave, ratioOf } from './AttachmentBubble.jsx';
import { formatDuration } from '../utils/attachments.js';
import { barsFor } from '../utils/voice.js';

// The bubbles of files that are still being sent (or failed), shown at the end of the thread like Telegram does.
export default function PendingUploads({ items, onCancel, onRetry, onDismiss }) {
  return (
    <>
      {items.map((u) => {
        const failed = u.status === 'failed';
        const status = failed ? 'failed' : 'loading';
        const click = () => (failed ? onRetry(u.id) : onCancel(u.id));
        const note = failed ? 'Upload failed' : u.status === 'queued' ? 'Waiting…' : undefined;

        return (
          <div key={u.id} className="bubble-row mine pending">
            {u.kind === 'Voice' ? (
              <div className="bubble attach attach-voice-bubble">
                <div className="voice">
                  <RoundButton status={status} progress={u.progress} idle={<PlayIcon />} onClick={click} label={failed ? 'Retry' : 'Cancel'} />
                  <div className="voice-main">
                    <VoiceWave bars={barsFor(u.waveform, u.id)} ratio={0} />
                    <div className="voice-info"><span>{note ?? formatDuration(u.durationSeconds)}</span></div>
                  </div>
                </div>
              </div>
            ) : u.kind === 'Image' && u.localUrl ? (
              <div className={`bubble attach-image ${u.caption ? 'has-caption' : ''}`}>
                <div className="attach-image-box uploading" style={{ aspectRatio: ratioOf(u.width, u.height) }}>
                  <img src={u.localUrl} alt={u.fileName} draggable={false} />
                  <div className="attach-image-overlay">
                    <RoundButton status={status} progress={u.progress} onClick={click} label={failed ? 'Retry' : 'Cancel'} />
                  </div>
                </div>
                {u.caption && <div className="attach-caption">{u.caption}</div>}
              </div>
            ) : (
              <div className="bubble attach">
                <FileView name={u.fileName} size={u.size} status={status} progress={u.progress} note={note}
                          icon={u.kind === 'Audio' ? <MusicIcon /> : u.kind === 'Video' ? <VideoIcon /> : undefined} onClick={click} />
                {u.caption && <div className="attach-caption">{u.caption}</div>}
              </div>
            )}
            {failed && (
              <div className="error small">
                {u.error} <button type="button" className="link small" onClick={() => onDismiss(u.id)}>Remove</button>
              </div>
            )}
          </div>
        );
      })}
    </>
  );
}
