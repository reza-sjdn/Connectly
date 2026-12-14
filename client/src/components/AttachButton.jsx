import { useRef } from 'react';
import { PaperclipIcon } from './Icons.jsx';

// The paperclip in the message box. Opens the system file picker (several files allowed).
export default function AttachButton({ onFiles }) {
  const input = useRef(null);

  function picked(e) {
    const files = Array.from(e.target.files ?? []);   // copy first: clearing the input empties the live FileList
    e.target.value = '';                               // so choosing the same file again works
    if (files.length > 0) onFiles(files);
  }

  return (
    <>
      <button type="button" className="attach-pick" aria-label="Attach a file" title="Attach a file"
              onClick={() => input.current?.click()}>
        <PaperclipIcon />
      </button>
      <input ref={input} type="file" multiple hidden onChange={picked} />
    </>
  );
}
