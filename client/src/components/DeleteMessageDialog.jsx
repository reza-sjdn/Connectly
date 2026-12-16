import { useEffect, useState } from 'react';

/**
 * Telegram-style delete confirmation.
 *
 * Private chat, my own message: "Also delete for {name}" (checked by default) -> delete for everyone or only for me.
 * Private chat, their message: can only be removed for me.
 * Group chat: deleting always removes the message for every member (author or admin).
 *
 * props
 *   mine        the signed-in user sent the message
 *   group       true in group chat
 *   otherName   private chat: first name of the other person
 *   onConfirm   (forEveryone) => Promise<void>
 *   onClose     () => void
 */
export default function DeleteMessageDialog({ mine, group = false, otherName, onConfirm, onClose }) {
  const [alsoOther, setAlsoOther] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    const onKey = (e) => { if (e.key === 'Escape') onClose(); };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [onClose]);

  const forEveryone = group || (mine && alsoOther);

  async function confirm() {
    setBusy(true);
    setError('');
    try { await onConfirm(forEveryone); onClose(); }
    catch (e) { setError(e.message); setBusy(false); }
  }

  return (
    <div className="overlay" onClick={onClose}>
      <div className="modal" role="dialog" aria-label="Delete message" onClick={(e) => e.stopPropagation()}>
        <h3>Delete message?</h3>
        {group && <p className="muted">This message will be deleted for all members of the group.</p>}
        {!group && !mine && <p className="muted">This message will be deleted only for you. {otherName} will still see it.</p>}
        {!group && mine && (
          <label className="check">
            <input type="checkbox" checked={alsoOther} onChange={(e) => setAlsoOther(e.target.checked)} />
            Also delete for {otherName}
          </label>
        )}
        {error && <div className="error">{error}</div>}
        <div className="row between">
          <button type="button" className="btn-outline" onClick={onClose} disabled={busy}>Cancel</button>
          <button type="button" className="btn-primary btn-danger" onClick={confirm} disabled={busy} autoFocus>
            {busy ? 'Deleting…' : 'Delete'}
          </button>
        </div>
      </div>
    </div>
  );
}
