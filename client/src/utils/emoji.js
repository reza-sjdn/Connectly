/** Insert text at the caret of an <input>/<textarea>. Returns the new value and where the caret should go. */
export function insertAtCaret(element, current, insert, maxLength = Infinity) {
  const start = element?.selectionStart ?? current.length;
  const end = element?.selectionEnd ?? current.length;
  const value = current.slice(0, start) + insert + current.slice(end);
  if (value.length > maxLength) return null;
  return { value, caret: start + insert.length };
}

// One to three emojis and nothing else -> rendered large, without a bubble (like Messenger).
const EMOJI_ONLY = /^(?:\p{Extended_Pictographic}(?:\uFE0F|\p{Emoji_Modifier})?(?:\u200D\p{Extended_Pictographic}(?:\uFE0F|\p{Emoji_Modifier})?)*\s*){1,3}$/u;
export const isEmojiOnly = (text) => EMOJI_ONLY.test(text.trim());
