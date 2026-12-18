import { useAuth } from '../context/AuthContext.jsx';
import { replyText } from '../utils/messages.js';

/**
 * The quoted message shown above a reply bubble. Click it to jump to the original.
 *   reply   { id, isDeleted, senderId, senderName, kind, text, fileName }
 *   onJump  (messageId) => void
 */
export default function ReplyQuote({ reply, onJump }) {
  const { user: me } = useAuth();
  const deleted = reply.isDeleted;
  const name = reply.senderId === me.id ? 'You' : reply.senderName;

  return (
    <button type="button" className={`reply-quote ${deleted ? 'deleted' : ''}`} disabled={deleted}
            title={deleted ? undefined : 'Go to message'} onClick={() => onJump?.(reply.id)}>
      {!deleted && <span className="reply-quote-name">{name}</span>}
      <span className="reply-quote-text">{replyText(reply)}</span>
    </button>
  );
}

/** The "Replying to ..." bar above the input (same place as the "Editing message" bar). */
export function ReplyBar({ reply, onCancel }) {
  const { user: me } = useAuth();
  const name = reply.senderId === me.id ? 'yourself' : reply.senderName;
  return (
    <div className="edit-bar reply-bar">
      <span className="edit-bar-title">↩ Reply to {name}</span>
      <span className="edit-bar-text">{replyText(reply)}</span>
      <button type="button" aria-label="Cancel reply" onClick={onCancel}>✕</button>
    </div>
  );
}
