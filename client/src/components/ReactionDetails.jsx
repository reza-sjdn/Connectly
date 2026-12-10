import { useEffect, useState } from 'react';
import { api } from '../api/client.js';
import { useAuth } from '../context/AuthContext.jsx';
import { reactionOf } from '../utils/reactions.js';
import Avatar from './Avatar.jsx';

// "Who reacted" dialog. Tapping my own row removes my reaction.
export default function ReactionDetails({ url, onRemoveMine, onClose }) {
  const { user: me } = useAuth();
  const [items, setItems] = useState(null);
  const [error, setError] = useState('');

  useEffect(() => {
    api(url).then(setItems).catch((e) => setError(e.message));
  }, [url]);

  return (
    <div className="overlay" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <div className="row between">
          <h3>Reactions</h3>
          <button className="link" onClick={onClose}>Close</button>
        </div>
        {error && <div className="error">{error}</div>}
        {!items && !error && <p className="muted">Loading…</p>}
        <ul className="user-list">
          {items?.map((r) => {
            const isMe = r.user.id === me.id;
            return (
              <li key={r.user.id} className={isMe ? 'reaction-row mine' : 'reaction-row'}
                  onClick={isMe ? () => { onRemoveMine(); onClose(); } : undefined}>
                <span className="user-link">
                  <Avatar url={r.user.avatarUrl} name={`${r.user.firstName} ${r.user.lastName}`} size={36} />
                  <span>
                    {r.user.firstName} {r.user.lastName}
                    {isMe && <span className="muted small block">Tap to remove</span>}
                  </span>
                </span>
                <span className="reaction-emoji" title={reactionOf(r.type)?.label}>{reactionOf(r.type)?.emoji}</span>
              </li>
            );
          })}
        </ul>
      </div>
    </div>
  );
}
