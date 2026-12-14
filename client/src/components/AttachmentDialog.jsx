import { useEffect, useState } from 'react';
import { formatBytes, guessKind } from '../utils/attachments.js';
import { CloseIcon, FileIcon, MusicIcon, VideoIcon } from './Icons.jsx';

// "Send file" dialog: preview, optional caption, and "send as plain file" for photos and songs.
export default function AttachmentDialog({ files: initial, onSend, onClose }) {
  const [files, setFiles] = useState(initial);
  const [caption, setCaption] = useState('');
  const [asFile, setAsFile] = useState(false);
  const [previews, setPreviews] = useState([]);

  useEffect(() => {
    const urls = files.map((f) => (guessKind(f) === 'Image' ? URL.createObjectURL(f) : null));
    setPreviews(urls);
    return () => urls.forEach((u) => u && URL.revokeObjectURL(u));
  }, [files]);

  useEffect(() => {
    const onKey = (e) => { if (e.key === 'Escape') onClose(); };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [onClose]);

  useEffect(() => { if (files.length === 0) onClose(); }, [files, onClose]);

  const kinds = files.map(guessKind);
  const hasMedia = kinds.some((k) => k !== 'File');
  const single = files.length === 1;
  const title = single ? (asFile || kinds[0] === 'File' ? 'Send file' : kinds[0] === 'Image' ? 'Send photo' : kinds[0] === 'Video' ? 'Send video' : 'Send song') : `Send ${files.length} files`;

  function submit(e) {
    e.preventDefault();
    onSend(files, caption, asFile);
  }

  return (
    <div className="overlay" onClick={onClose}>
      <form className="modal attach-dialog" onClick={(e) => e.stopPropagation()} onSubmit={submit}>
        <div className="row between">
          <h3>{title}</h3>
          <button type="button" className="link" onClick={onClose}>Cancel</button>
        </div>

        {single && kinds[0] === 'Image' && !asFile && previews[0] && (
          <div className="attach-dialog-preview"><img src={previews[0]} alt={files[0].name} /></div>
        )}

        <ul className="attach-dialog-list">
          {files.map((f, i) => (
            <li key={`${f.name}-${f.size}-${i}`}>
              <span className="attach-dialog-thumb">
                {previews[i] && !asFile ? <img src={previews[i]} alt="" /> : kinds[i] === 'Audio' && !asFile ? <MusicIcon /> : kinds[i] === 'Video' && !asFile ? <VideoIcon /> : <FileIcon />}
              </span>
              <span className="attach-dialog-name">
                <span className="attach-name" title={f.name}>{f.name}</span>
                <span className="muted small">{formatBytes(f.size)}</span>
              </span>
              {!single && (
                <button type="button" className="attach-dialog-remove" aria-label={`Remove ${f.name}`}
                        onClick={() => setFiles((all) => all.filter((_, idx) => idx !== i))}>
                  <CloseIcon size={16} />
                </button>
              )}
            </li>
          ))}
        </ul>

        {hasMedia && (
          <label className="check">
            <input type="checkbox" checked={asFile} onChange={(e) => setAsFile(e.target.checked)} />
            Send as plain file{files.length > 1 ? 's' : ''} (no preview or player)
          </label>
        )}

        <input autoFocus value={caption} maxLength={2000} onChange={(e) => setCaption(e.target.value)}
               placeholder={single ? 'Add a caption…' : 'Add a caption (goes with the first file)…'} />

        <div className="row end">
          <button type="submit" className="btn-primary">Send{files.length > 1 ? ` ${files.length} files` : ''}</button>
        </div>
      </form>
    </div>
  );
}
