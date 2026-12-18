// Helpers for editing and deleting chat messages (private chat and group chat share them).

/** Telegram allows editing for 48 hours after sending. The server enforces it; this only decides whether to show "Edit". */
export const EDIT_WINDOW_MS = 48 * 60 * 60 * 1000;

const toTime = (iso) => new Date(/[zZ]$|[+-]\d{2}:?\d{2}$/.test(iso) ? iso : `${iso}Z`).getTime();

/** My own message, not a voice message, and still inside the 48 h window. */
export function canEditMessage(message, mine) {
  if (!mine || message.attachment?.kind === 'Voice') return false;
  return Date.now() - toTime(message.createdAtUtc) <= EDIT_WINDOW_MS;
}

/** One-line text for the "Editing message" bar. */
export function messagePreview(message) {
  if (message.content) return message.content;
  const labels = { Image: '📷 Photo', Video: '🎬 Video', Audio: '🎵 Song', File: '📎 File', Voice: '🎤 Voice message' };
  return labels[message.attachment?.kind] ?? '';
}

/** Apply a live or local "message edited" change. Replies that quote this message get the new text too. */
export const applyEdit = (messages, change) =>
  messages.map((m) => {
    if (!change.editedAtUtc) return m;
    if (m.id === change.id) return { ...m, content: change.content, editedAtUtc: change.editedAtUtc };
    if (m.replyTo?.id === change.id && !m.replyTo.isDeleted) return { ...m, replyTo: { ...m.replyTo, text: snippet(change.content) } };
    return m;
  });

/** Remove a message from the thread. Replies that quoted it keep their place and show "Deleted message". */
export const removeMessage = (messages, id) =>
  messages
    .filter((m) => m.id !== id)
    .map((m) => (m.replyTo?.id === id && !m.replyTo.isDeleted ? { ...m, replyTo: { id, isDeleted: true } } : m));

export const errorText = (err) => (err.errors ? Object.values(err.errors).flat().join(' ') : err.message);

// ---------------------------------------------------------------------------------------------
// Replies (Telegram-style). A reply carries `replyTo`: { id, isDeleted, senderId, senderName, kind, text, fileName, durationSeconds }
// ---------------------------------------------------------------------------------------------
const REPLY_SNIPPET = 120;
const KIND_LABEL = { Image: '📷 Photo', Video: '🎬 Video', Audio: '🎵 Song', File: '📎 File', Voice: '🎤 Voice message' };

const snippet = (text) => {
  const one = (text ?? '').replace(/\s+/g, ' ').trim();
  return one.length > REPLY_SNIPPET ? `${one.slice(0, REPLY_SNIPPET)}…` : one;
};

/** What the composer's "Reply to" bar and the quote show: the text, or a label for the photo / song / voice / file. */
export function replyText(reply) {
  if (reply.isDeleted) return 'Deleted message';
  const kind = reply.kind ?? 'Text';
  if (kind === 'Text') return reply.text ?? '';
  const label = kind === 'File' && reply.fileName ? `📎 ${reply.fileName}` : KIND_LABEL[kind] ?? '';
  return reply.text ? `${label.split(' ')[0]} ${reply.text}` : label;
}

/** The quote of a message I am about to reply to (same shape the server sends). */
export const buildReplyTarget = (message, senderId, senderName) => ({
  id: message.id,
  isDeleted: false,
  senderId,
  senderName,
  kind: message.attachment?.kind ?? 'Text',
  text: snippet(message.content),
  fileName: message.attachment?.fileName ?? null,
  durationSeconds: message.attachment?.durationSeconds ?? null,
});

/** Scrolls to a message that is already on screen and flashes it. False when it is not rendered. */
export function scrollToMessage(id) {
  const row = document.querySelector(`[data-message-id="${id}"]`);
  if (!row) return false;
  row.scrollIntoView({ block: 'center', behavior: 'smooth' });
  row.classList.remove('flash');
  void row.offsetWidth;            // restart the animation when jumping to the same message twice
  row.classList.add('flash');
  setTimeout(() => row.classList.remove('flash'), 1600);
  return true;
}

/**
 * Jump to the quoted message. If it is further up than what is loaded, older pages are loaded until it shows up
 * (at most 20 pages). `fetchOlder(cursor)` must load that page into the thread and return it ({ items, nextCursor }).
 */
export async function jumpToMessage(id, cursor, fetchOlder) {
  if (scrollToMessage(id)) return true;
  let next = cursor;
  for (let i = 0; next && i < 20; i += 1) {
    const page = await fetchOlder(next);
    next = page.nextCursor;
    if (page.items.some((m) => m.id === id)) {
      await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));   // wait for the render
      return scrollToMessage(id);
    }
  }
  return false;
}
