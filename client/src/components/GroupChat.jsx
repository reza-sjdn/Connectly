import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../api/client.js';
import { useAuth } from '../context/AuthContext.jsx';
import { useAttachmentFlow } from '../hooks/useAttachmentFlow.js';
import { useVoiceRecorder } from '../hooks/useVoiceRecorder.js';
import { useHubEvent } from '../realtime/RealtimeContext.jsx';
import { insertAtCaret } from '../utils/emoji.js';
import { applyEdit, buildReplyTarget, canEditMessage, errorText, jumpToMessage, messagePreview, removeMessage } from '../utils/messages.js';
import { applyReactionsChange, withReactions } from '../utils/reactions.js';
import { timeAgo } from '../utils/time.js';
import AttachButton from './AttachButton.jsx';
import AttachmentDialog from './AttachmentDialog.jsx';
import DeleteMessageDialog from './DeleteMessageDialog.jsx';
import EmojiPicker from './EmojiPicker.jsx';
import PendingUploads from './PendingUploads.jsx';
import ReactableBubble from './ReactableBubble.jsx';
import { ReplyBar } from './ReplyQuote.jsx';
import { VoiceMicButton, VoiceRecordingBar } from './VoiceRecorder.jsx';

export default function GroupChat({ groupId, isAdmin = false }) {
  const { user: me } = useAuth();
  const [messages, setMessages] = useState([]);   // oldest -> newest
  const [cursor, setCursor] = useState(null);
  const [loading, setLoading] = useState(true);
  const [text, setText] = useState('');
  const [error, setError] = useState('');
  const [editing, setEditing] = useState(null);
  const [deleting, setDeleting] = useState(null);
  const [replyTo, setReplyTo] = useState(null);   // the quote of the message I am replying to
  const bottomRef = useRef(null);
  const inputRef = useRef(null);
  const stick = useRef(true);

  useEffect(() => {
    let cancelled = false;
    api(`/api/groups/${groupId}/messages?pageSize=30`)
      .then((page) => { if (!cancelled) { setMessages([...page.items].reverse()); setCursor(page.nextCursor); } })
      .catch((e) => { if (!cancelled) setError(e.message); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [groupId]);

  useEffect(() => { setReplyTo(null); }, [groupId]);

  useEffect(() => {
    if (stick.current) bottomRef.current?.scrollIntoView({ block: 'end' });
  }, [messages]);

  const add = (m) => {
    stick.current = true;
    setMessages((prev) => (prev.some((x) => x.id === m.id) ? prev : [...prev, m]));
  };

  // Files, photos and songs: pick / drop / paste -> dialog -> upload with progress
  const files = useAttachmentFlow({
    endpoint: `/api/groups/${groupId}/attachments`,
    pathFor: (m) => `/api/groups/${groupId}/messages/${m.id}/attachment`,
    onSent: add,
    onQueued: () => { stick.current = true; setReplyTo(null); },
    replyToId: replyTo?.id,
  });

  useEffect(() => {
    if (stick.current) bottomRef.current?.scrollIntoView({ block: 'end' });
  }, [files.pending]);

  // Voice messages: mic -> record -> send. The finished recording goes through the same upload queue as files.
  const voice = useVoiceRecorder({ onRecorded: files.sendVoice, onError: setError });

  useHubEvent('GroupMessageReceived', (m) => { if (m.groupId === groupId) add(m); });

  // A member edited or deleted a message (admins can delete anyone's).
  useHubEvent('GroupMessageEdited', (change) => {
    stick.current = false;
    setMessages((prev) => applyEdit(prev, change));
  });

  useHubEvent('GroupMessageDeleted', (change) => {
    if (change.groupId !== groupId) return;
    stick.current = false;
    setMessages((prev) => removeMessage(prev, change.id));
    if (editing?.id === change.id) cancelEdit();
    if (deleting?.id === change.id) setDeleting(null);
    setReplyTo((r) => (r?.id === change.id ? null : r));   // cannot reply to a message that is gone
  });

  // A member changed a reaction. Message ids are unique, so events for other groups simply match nothing.
  // Do not auto-scroll: the reacted message is usually somewhere up in the history.
  useHubEvent('GroupMessageReactionsChanged', (change) => {
    stick.current = false;
    setMessages((prev) => applyReactionsChange(prev, change, me.id));
  });

  function updateReactions(messageId, reactions) {
    stick.current = false;
    setMessages((prev) => withReactions(prev, messageId, reactions));
  }

  function insertEmoji(emoji) {
    const el = inputRef.current;
    const result = insertAtCaret(el, text, emoji, 2000);
    if (!result) return;
    setText(result.value);
    requestAnimationFrame(() => { el?.focus(); el?.setSelectionRange(result.caret, result.caret); });
  }

  async function loadOlder(from = cursor) {
    const page = await api(`/api/groups/${groupId}/messages?pageSize=30&cursor=${encodeURIComponent(from)}`);
    stick.current = false;
    setMessages((prev) => [...[...page.items].reverse(), ...prev]);
    setCursor(page.nextCursor);
    return page;
  }

  // Click on the quote above a reply: scroll to the original (loading older messages if it is far back).
  async function jumpToReply(id) {
    try {
      if (!(await jumpToMessage(id, cursor, loadOlder))) setError('That message is too far back to find.');
    } catch (e) { setError(errorText(e)); }
  }

  function startReply(m) {
    setError('');
    if (editing) cancelEdit();
    setReplyTo(buildReplyTarget(m, m.sender.id, `${m.sender.firstName} ${m.sender.lastName}`));
    requestAnimationFrame(() => inputRef.current?.focus());
  }

  function startEdit(m) {
    setError('');
    setReplyTo(null);
    setEditing(m);
    setText(m.content);
    requestAnimationFrame(() => inputRef.current?.focus());
  }

  function cancelEdit() {
    setEditing(null);
    setText('');
  }

  async function saveEdit() {
    const content = text.trim();
    if (!content && !editing.attachment) return;
    if (content === editing.content) { cancelEdit(); return; }
    setError('');
    try {
      const change = await api(`/api/groups/${groupId}/messages/${editing.id}`, { method: 'PUT', body: { content } });
      stick.current = false;
      setMessages((prev) => applyEdit(prev, change));
      cancelEdit();
    } catch (err) { setError(errorText(err)); }
  }

  async function deleteMessage() {
    await api(`/api/groups/${groupId}/messages/${deleting.id}`, { method: 'DELETE' });
    stick.current = false;
    setMessages((prev) => removeMessage(prev, deleting.id));
    if (editing?.id === deleting.id) cancelEdit();
    setReplyTo((r) => (r?.id === deleting.id ? null : r));
  }

  function onInputKeyDown(e) {
    if (e.key === 'Escape' && editing) { e.preventDefault(); cancelEdit(); return; }
    if (e.key === 'Escape' && replyTo) { e.preventDefault(); setReplyTo(null); return; }
    if (e.key === 'ArrowUp' && !editing && !text) {
      const last = [...messages].reverse().find((m) => m.sender.id === me.id && canEditMessage(m, true));
      if (last) { e.preventDefault(); startEdit(last); }
    }
  }

  async function send(e) {
    e.preventDefault();
    if (editing) { await saveEdit(); return; }
    const content = text.trim();
    if (!content) return;
    const quoted = replyTo;
    setText('');
    setReplyTo(null);
    setError('');
    try { add(await api(`/api/groups/${groupId}/messages`, { method: 'POST', body: { content, replyToMessageId: quoted?.id ?? null } })); }
    catch (err) { setText(content); setReplyTo(quoted); setError(errorText(err)); }
  }

  if (loading) return <div className="card muted">Loading…</div>;

  return (
    <div className="card chat-pane">
      <div className={`thread ${files.dragging ? 'drop-active' : ''}`} style={{ height: 480 }} {...files.dropProps}>
        <div className="thread-body">
          {cursor && <button className="link small" onClick={() => loadOlder()}>Load older messages</button>}
          {messages.length === 0 && <p className="muted small center">No messages yet. Say hi to the group 👋</p>}
          {messages.map((m) => {
            const mine = m.sender.id === me.id;
            return (
              <div key={m.id} data-message-id={m.id} className={`bubble-row ${mine ? 'mine' : 'theirs'}`}>
                {!mine && (
                  <Link to={`/profile/${m.sender.id}`} className="muted small">
                    {m.sender.firstName} {m.sender.lastName} · {timeAgo(m.createdAtUtc)}
                  </Link>
                )}
                <ReactableBubble
                  message={m}
                  mine={mine}
                  reactionsUrl={`/api/groups/${groupId}/messages/${m.id}`}
                  onChange={updateReactions}
                  onEdit={canEditMessage(m, mine) ? startEdit : undefined}
                  onDelete={mine || isAdmin ? setDeleting : undefined}
                  onReply={startReply}
                  onJumpToReply={jumpToReply}
                />
              </div>
            );
          })}
          <PendingUploads items={files.pending} onCancel={files.cancel} onRetry={files.retry} onDismiss={files.dismiss} />
          <div ref={bottomRef} />
        </div>
        {error && <div className="error">{error}</div>}
        {files.notice && <div className="error">{files.notice} <button type="button" className="link small" onClick={files.clearNotice}>OK</button></div>}
        {editing && (
          <div className="edit-bar">
            <span className="edit-bar-title">✎ Editing message</span>
            <span className="edit-bar-text">{messagePreview(editing)}</span>
            <button type="button" aria-label="Cancel editing" onClick={cancelEdit}>✕</button>
          </div>
        )}
        {replyTo && !editing && <ReplyBar reply={replyTo} onCancel={() => setReplyTo(null)} />}
        <form className="thread-form" onSubmit={send}>
          {voice.status === 'recording' ? <VoiceRecordingBar recorder={voice} /> : (
            <>
              <AttachButton onFiles={files.openDraft} />
              <EmojiPicker onPick={insertEmoji} />
              <input ref={inputRef} value={text} maxLength={2000} placeholder="Message the group" onChange={(e) => setText(e.target.value)} onKeyDown={onInputKeyDown} onPaste={files.onPaste} />
              {editing
                ? <button className="btn-primary" disabled={!text.trim() && !editing.attachment}>Save</button>
                : text.trim() || !voice.supported
                ? <button className="btn-primary" disabled={!text.trim()}>Send</button>
                : <VoiceMicButton recorder={voice} />}
            </>
          )}
        </form>

        {deleting && <DeleteMessageDialog group mine={deleting.sender.id === me.id} onConfirm={deleteMessage} onClose={() => setDeleting(null)} />}

        {files.draft && <AttachmentDialog files={files.draft} onSend={files.sendDraft} onClose={files.closeDraft} />}
      </div>
    </div>
  );
}
