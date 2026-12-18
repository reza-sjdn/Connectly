import { useEffect, useRef, useState } from 'react';
import { api } from '../api/client.js';
import { isEmojiOnly } from '../utils/emoji.js';
import { REACTIONS, mineOf, reactionOf } from '../utils/reactions.js';
import AttachmentBubble from './AttachmentBubble.jsx';
import ReactionDetails from './ReactionDetails.jsx';
import ReplyQuote from './ReplyQuote.jsx';

/**
 * A chat bubble that can be reacted to. Used by private chat and group chat.
 *
 * props
 *   message      the message (needs id, content, reactions; attachment when it carries a photo, song or file)
 *   mine         true when the signed-in user sent it
 *   title        optional tooltip (e.g. the full date)
 *   reactionsUrl base URL of the message on the API:
 *                  private chat: /api/chat/messages/{id}
 *                  group chat:   /api/groups/{groupId}/messages/{id}
 *   onChange     (messageId, reactions) => void   called with the server's updated chips
 *   onEdit       (message) => void   omit when the user may not edit this message (hides "Edit")
 *   onDelete     (message) => void   omit when the user may not delete this message (hides "Delete")
 *   onReply      (message) => void   start a reply to this message (any kind: text, photo, song, voice, file)
 *   onJumpToReply (messageId) => void   called when the quote above a reply is clicked
 */
export default function ReactableBubble({ message, mine, title, reactionsUrl, onChange, onEdit, onDelete, onReply, onJumpToReply }) {
  const [menuOpen, setMenuOpen] = useState(false);
  const [pickerOpen, setPickerOpen] = useState(false);
  const [pickerBelow, setPickerBelow] = useState(false);
  const [detailsOpen, setDetailsOpen] = useState(false);
  const [error, setError] = useState('');
  const lineRef = useRef(null);

  const reactions = message.reactions ?? [];
  const myReaction = mineOf(reactions);

  const hasMenu = Boolean(onReply || onEdit || onDelete);

  // Close the picker / menu when clicking/tapping anywhere else, or pressing Escape
  useEffect(() => {
    if (!pickerOpen && !menuOpen) return undefined;
    const close = (e) => {
      if (e.type === 'keydown') { if (e.key === 'Escape') { setPickerOpen(false); setMenuOpen(false); } return; }
      if (!lineRef.current?.contains(e.target)) { setPickerOpen(false); setMenuOpen(false); }
    };
    document.addEventListener('keydown', close);
    document.addEventListener('mousedown', close);
    document.addEventListener('touchstart', close);
    return () => {
      document.removeEventListener('keydown', close);
      document.removeEventListener('mousedown', close);
      document.removeEventListener('touchstart', close);
    };
  }, [pickerOpen, menuOpen]);

  function togglePicker() {
    if (!pickerOpen) {
      // The message list scrolls and clips its content: near its top edge open the picker downwards.
      const line = lineRef.current;
      const body = line?.closest('.thread-body');
      const spaceAbove = line && body ? line.getBoundingClientRect().top - body.getBoundingClientRect().top : 999;
      setPickerBelow(spaceAbove < 64);
    }
    setMenuOpen(false);
    setPickerOpen((v) => !v);
  }

  function toggleMenu() {
    setPickerOpen(false);
    setMenuOpen((v) => !v);
  }

  // Right-click (desktop) opens the same menu as the "⋯" button, like Telegram.
  function onContextMenu(e) {
    if (!hasMenu) return;
    e.preventDefault();
    toggleMenu();
  }

  // Picking my current reaction again removes it (same as Messenger); picking another one switches.
  async function choose(type) {
    setPickerOpen(false);
    setError('');
    try {
      const updated = type === myReaction
        ? await api(`${reactionsUrl}/reaction`, { method: 'DELETE' })
        : await api(`${reactionsUrl}/reaction`, { method: 'PUT', body: { type } });
      onChange(message.id, updated);
    } catch (e) { setError(e.message); }
  }

  return (
    <>
      {message.replyTo && <ReplyQuote reply={message.replyTo} onJump={onJumpToReply} />}

      <div className="bubble-line" ref={lineRef} onContextMenu={onContextMenu}>
        {message.attachment
          ? <AttachmentBubble message={message} path={`${reactionsUrl}/attachment`} title={title} />
          : <div className={`bubble ${isEmojiOnly(message.content) ? 'emoji-only' : ''}`} title={title}>{message.content}</div>}

        <button type="button" className={`react-btn ${pickerOpen ? 'open' : ''}`} aria-label="React to message" onClick={togglePicker}>☺</button>

        {onReply && <button type="button" className="react-btn" aria-label="Reply" title="Reply" onClick={() => onReply(message)}>↩</button>}

        {hasMenu && (
          <button type="button" className={`react-btn ${menuOpen ? 'open' : ''}`} aria-label="Message actions" aria-haspopup="menu" onClick={toggleMenu}>⋯</button>
        )}

        {menuOpen && (
          <div className="msg-menu" role="menu">
            {onReply && <button type="button" role="menuitem" onClick={() => { setMenuOpen(false); onReply(message); }}>↩ Reply</button>}
            {onEdit && <button type="button" role="menuitem" onClick={() => { setMenuOpen(false); onEdit(message); }}>✎ Edit</button>}
            {onDelete && <button type="button" role="menuitem" className="danger" onClick={() => { setMenuOpen(false); onDelete(message); }}>🗑 Delete</button>}
          </div>
        )}

        {pickerOpen && (
          <div className={`reaction-picker ${pickerBelow ? 'below' : ''}`} role="menu">
            {REACTIONS.map((r) => (
              <button key={r.type} type="button" role="menuitem" title={r.label}
                      className={r.type === myReaction ? 'selected' : ''} onClick={() => choose(r.type)}>
                {r.emoji}
              </button>
            ))}
          </div>
        )}
      </div>

      {message.editedAtUtc && <div className="edited-mark" title={`Edited ${new Date(/[zZ]$/.test(message.editedAtUtc) ? message.editedAtUtc : `${message.editedAtUtc}Z`).toLocaleString()}`}>edited</div>}

      {reactions.length > 0 && (
        <div className="reaction-chips">
          {reactions.map((r) => (
            <button key={r.type} type="button" className={`reaction-chip ${r.reactedByMe ? 'mine' : ''}`}
                    title={`${reactionOf(r.type)?.label ?? r.type} - see who reacted`} onClick={() => setDetailsOpen(true)}>
              <span>{reactionOf(r.type)?.emoji}</span>
              <span>{r.count}</span>
            </button>
          ))}
        </div>
      )}

      {error && <div className="error small">{error}</div>}

      {detailsOpen && (
        <ReactionDetails url={`${reactionsUrl}/reactions`} onRemoveMine={() => choose(myReaction)} onClose={() => setDetailsOpen(false)} />
      )}
    </>
  );
}
