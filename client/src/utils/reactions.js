// The server stores only the reaction TYPE. The glyph shown for each type is defined here,
// so the look can change without touching the database. Order = enum order on the server.
export const REACTIONS = [
  { type: 'Heart', emoji: '❤️', label: 'Love' },
  { type: 'Like', emoji: '👍', label: 'Like' },
  { type: 'Smile', emoji: '😊', label: 'Smile' },
  { type: 'Laugh', emoji: '😂', label: 'Haha' },
  { type: 'Wow', emoji: '😮', label: 'Wow' },
  { type: 'Sad', emoji: '😢', label: 'Sad' },
  { type: 'Angry', emoji: '😡', label: 'Angry' },
  { type: 'Thanks', emoji: '🙏', label: 'Thanks' },
];

export const reactionOf = (type) => REACTIONS.find((r) => r.type === type);
const order = (type) => REACTIONS.findIndex((r) => r.type === type);

/** The reaction I gave to a message (or null). */
export const mineOf = (reactions) => reactions?.find((r) => r.reactedByMe)?.type ?? null;

/** Replace one message's reaction chips (used with the response of PUT/DELETE .../reaction). */
export const withReactions = (messages, messageId, reactions) =>
  messages.map((m) => (m.id === messageId ? { ...m, reactions } : m));

/**
 * Apply a live "reactions changed" event. The server sends authoritative, viewer-neutral counts plus who acted,
 * so "reacted by me" is worked out here: if I was the actor it is what I now have, otherwise it is unchanged.
 */
export function applyReactionsChange(messages, change, myId) {
  return messages.map((m) => {
    if (m.id !== change.messageId) return m;
    const mine = change.actorId === myId ? change.actorReaction : mineOf(m.reactions);
    const reactions = change.counts
      .map((c) => ({ type: c.type, count: c.count, reactedByMe: c.type === mine }))
      .sort((a, b) => b.count - a.count || order(a.type) - order(b.type));
    return { ...m, reactions };
  });
}
