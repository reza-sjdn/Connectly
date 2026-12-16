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

/** Apply a live or local "message edited" change. Reactions and everything else stay untouched. */
export const applyEdit = (messages, change) =>
  messages.map((m) => (m.id === change.id && change.editedAtUtc
    ? { ...m, content: change.content, editedAtUtc: change.editedAtUtc }
    : m));

export const removeMessage = (messages, id) => messages.filter((m) => m.id !== id);

export const errorText = (err) => (err.errors ? Object.values(err.errors).flat().join(' ') : err.message);
