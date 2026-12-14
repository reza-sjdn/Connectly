import { useEffect, useState } from 'react';
import { formatBytes, saveBlob } from '../utils/attachments.js';
import { CloseIcon, DownloadIcon } from './Icons.jsx';

// Full-screen photo viewer (click a photo in the chat). Esc or a click outside closes it; the button saves the original.
export default function ImageViewer({ src, fileName, sizeBytes, onClose }) {
  const [saved, setSaved] = useState(false);

  useEffect(() => {
    const onKey = (e) => { if (e.key === 'Escape') onClose(); };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [onClose]);

  async function save() {
    const blob = await (await fetch(src)).blob();   // src is a local blob: URL, so this does not hit the server again
    saveBlob(blob, fileName);
    setSaved(true);
  }

  return (
    <div className="viewer" onClick={onClose} role="dialog" aria-label="Photo">
      <div className="viewer-bar" onClick={(e) => e.stopPropagation()}>
        <div className="viewer-title">
          <strong>{fileName}</strong>
          {sizeBytes > 0 && <span> · {formatBytes(sizeBytes)}</span>}
        </div>
        <div className="viewer-actions">
          <button type="button" onClick={save} title="Save to Downloads" aria-label="Save to Downloads">
            <DownloadIcon size={22} />
          </button>
          <button type="button" onClick={onClose} title="Close" aria-label="Close"><CloseIcon size={24} /></button>
        </div>
      </div>
      <img src={src} alt={fileName} onClick={(e) => e.stopPropagation()} />
      {saved && <div className="viewer-toast">Saved to your Downloads</div>}
    </div>
  );
}
