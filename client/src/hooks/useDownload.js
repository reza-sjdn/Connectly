import { useCallback, useEffect, useRef, useState } from 'react';
import { apiBlob } from '../api/client.js';
import { markSaved, saveBlob, wasSaved } from '../utils/attachments.js';

/**
 * "Save to Downloads" for one attachment, with progress and cancel.
 * status: idle -> loading -> done (or error). Starting again after done saves the file again.
 */
export function useDownload({ path, fileName, id }) {
  const [state, setState] = useState(() => ({ status: wasSaved(id) ? 'done' : 'idle', progress: 0, error: '' }));
  const ctrl = useRef(null);
  const mounted = useRef(true);

  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; ctrl.current?.abort(); };
  }, []);

  const start = useCallback(async () => {
    const controller = new AbortController();
    ctrl.current = controller;
    setState({ status: 'loading', progress: 0, error: '' });
    try {
      const blob = await apiBlob(`${path}${path.includes('?') ? '&' : '?'}download=true`, {
        signal: controller.signal,
        onProgress: (p) => mounted.current && setState((s) => (s.status === 'loading' ? { ...s, progress: p } : s)),
      });
      saveBlob(blob, fileName);
      markSaved(id);
      if (mounted.current) setState({ status: 'done', progress: 1, error: '' });
    } catch (e) {
      if (!mounted.current) return;
      if (e.name === 'AbortError') setState({ status: 'idle', progress: 0, error: '' });
      else setState({ status: 'error', progress: 0, error: e.message || 'Download failed' });
    }
  }, [path, fileName, id]);

  const cancel = useCallback(() => ctrl.current?.abort(), []);

  return { ...state, start, cancel };
}
