import { useEffect, useRef, useState } from 'react';

/**
 * The emoji-mart picker (https://github.com/missive/emoji-mart), mounted into a div.
 *
 * We use the core `emoji-mart` package instead of `@emoji-mart/react`: the React wrapper declares support for
 * React 16-18 only, so `npm install` would fail with a peer-dependency error on React 19.
 * The library is loaded on first open (dynamic import), so the ~100 KB of emoji data is not in the main bundle.
 */
function EmojiMart({ onPick }) {
  const holder = useRef(null);
  const onPickRef = useRef(onPick);
  onPickRef.current = onPick;
  const [ready, setReady] = useState(false);

  useEffect(() => {
    let cancelled = false;
    let picker;

    (async () => {
      const [{ Picker }, { default: data }] = await Promise.all([import('emoji-mart'), import('@emoji-mart/data')]);
      if (cancelled || !holder.current) return;

      picker = new Picker({
        data,
        set: 'native',                 // use the operating system's emoji glyphs
        theme: 'light',
        previewPosition: 'none',
        skinTonePosition: 'search',
        navPosition: 'bottom',
        maxFrequentRows: 1,
        perLine: window.innerWidth < 420 ? 7 : 8,
        autoFocus: false,              // do not steal focus (and pop up the keyboard on phones)
        onEmojiSelect: (emoji) => onPickRef.current(emoji.native),
      });
      holder.current.appendChild(picker);
      setReady(true);
    })();

    return () => { cancelled = true; picker?.remove(); };
  }, []);

  return (
    <div ref={holder} className="emoji-mart-holder">
      {!ready && <span className="muted small emoji-loading">Loading emojis…</span>}
    </div>
  );
}

// The button in the message composer. The picker stays open so several emojis can be added in a row.
export default function EmojiPicker({ onPick }) {
  const [open, setOpen] = useState(false);
  const ref = useRef(null);

  useEffect(() => {
    if (!open) return undefined;
    const close = (e) => { if (!ref.current?.contains(e.target)) setOpen(false); };
    document.addEventListener('mousedown', close);
    document.addEventListener('touchstart', close);
    return () => {
      document.removeEventListener('mousedown', close);
      document.removeEventListener('touchstart', close);
    };
  }, [open]);

  return (
    <div className="emoji-picker-wrap" ref={ref}>
      <button type="button" className="emoji-btn" aria-label="Add emoji" onClick={() => setOpen((v) => !v)}>😊</button>
      {open && (
        <div className="emoji-popover">
          <EmojiMart onPick={onPick} />
        </div>
      )}
    </div>
  );
}
