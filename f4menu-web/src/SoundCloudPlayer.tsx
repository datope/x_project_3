import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * SoundCloud Widget API. https://developers.soundcloud.com/docs/api/html5-widget
 * — next()/prev() для плейлиста; skip(index) — прыжок на трек по индексу (не «следующий»).
 */
type ScWidget = {
  bind: (event: unknown, listener: () => void) => void;
  toggle: () => void;
  play: () => void;
  pause: () => void;
  next: () => void;
  prev: () => void;
  setVolume: (volume: number) => void;
  /** Текущая позиция в мс (SoundCloud Widget API). */
  getPosition?: (callback: (positionMs: number) => void) => void;
  /** Позиция в мс — имя в API может быть seek или seekTo. */
  seek?: (positionMs: number) => void;
  seekTo?: (positionMs: number) => void;
};

type ScWidgetFactory = ((el: HTMLIFrameElement) => ScWidget) & {
  Events: { READY: string; [k: string]: string };
};

declare global {
  interface Window {
    SC?: { Widget: ScWidgetFactory };
  }
}

const SC_API = 'https://w.soundcloud.com/player/api.js';

function loadScApi(): Promise<void> {
  return new Promise((resolve, reject) => {
    if (window.SC?.Widget) {
      resolve();
      return;
    }
    const existing = document.querySelector<HTMLScriptElement>('script[data-sc-widget-api]');
    if (existing) {
      existing.addEventListener('load', () => resolve());
      existing.addEventListener('error', () => reject(new Error('SoundCloud api.js failed')));
      return;
    }
    const script = document.createElement('script');
    script.src = SC_API;
    script.async = true;
    script.setAttribute('data-sc-widget-api', '1');
    script.onload = () => resolve();
    script.onerror = () => reject(new Error('SoundCloud api.js failed'));
    document.body.appendChild(script);
  });
}

/**
 * Обертка для WebPanel в s&box: iframe + Widget API + хоткеи.
 * URL: ?mode=soundcloud&player=<urlencode полного w.soundcloud.com/player/?...>
 */
export default function SoundCloudPlayer() {
  const params = new URLSearchParams(window.location.search);
  const playerUrl = params.get('player')?.trim() ?? '';

  const iframeRef = useRef<HTMLIFrameElement>(null);
  const widgetRef = useRef<ScWidget | null>(null);
  const [error, setError] = useState<string | null>(null);

  const VOLUME_DEFAULT = 80;
  const [volume, setVolume] = useState(VOLUME_DEFAULT);
  const volumeRef = useRef(VOLUME_DEFAULT);

  const applyVolume = useCallback((v: number) => {
    const w = widgetRef.current;
    if (!w) return;
    try { w.setVolume(v); } catch { /* ignore */ }
  }, []);

  const applyBridgeHashToggle = useCallback(() => {
    if (!window.location.hash.includes('sbox-sctoggle=')) return;

    const finish = () => {
      const { pathname, search } = window.location;
      window.history.replaceState(null, '', pathname + search);
    };

    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (w) {
        try {
          w.toggle();
        } catch {
          /* ignore */
        }
        finish();
        return;
      }
      if (n < 40) window.setTimeout(() => attempt(n + 1), 50);
    };

    attempt(0);
  }, []);

  /** Мост из s&box: #sbox-scpause=N — принудительная пауза (выход из машины). */
  const applyBridgeHashPause = useCallback(() => {
    if (!window.location.hash.includes('sbox-scpause=')) return;

    const finish = () => {
      const { pathname, search } = window.location;
      window.history.replaceState(null, '', pathname + search);
    };

    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (w) {
        try {
          w.pause();
        } catch {
          /* ignore */
        }
        finish();
        return;
      }
      if (n < 40) window.setTimeout(() => attempt(n + 1), 50);
    };

    attempt(0);
  }, []);

  /** Мост из s&box: #sbox-scnext=N — следующий трек. */
  const applyBridgeHashNext = useCallback(() => {
    if (!window.location.hash.includes('sbox-scnext=')) return;
    const finish = () => {
      const { pathname, search } = window.location;
      window.history.replaceState(null, '', pathname + search);
    };
    const w = widgetRef.current;
    if (w) {
      try { w.next(); } catch { /* ignore */ }
    }
    finish();
  }, []);

  /** Мост из s&box: #sbox-scprev=N — предыдущий трек. */
  const applyBridgeHashPrev = useCallback(() => {
    if (!window.location.hash.includes('sbox-scprev=')) return;
    const finish = () => {
      const { pathname, search } = window.location;
      window.history.replaceState(null, '', pathname + search);
    };
    const w = widgetRef.current;
    if (w) {
      try { w.prev(); } catch { /* ignore */ }
    }
    finish();
  }, []);

  /** Мост из s&box: #sbox-scvolume=N — выставить громкость 0-100. */
  const applyBridgeHashVolume = useCallback(() => {
    if (!window.location.hash.includes('sbox-scvolume=')) return;
    const finish = () => {
      const { pathname, search } = window.location;
      window.history.replaceState(null, '', pathname + search);
    };
    const raw = window.location.hash.startsWith('#')
      ? window.location.hash.slice(1)
      : window.location.hash;
    const p = new URLSearchParams(raw);
    const volStr = p.get('sbox-scvolume');
    if (volStr !== null) {
      const v = Math.max(0, Math.min(100, parseInt(volStr, 10)));
      if (!Number.isNaN(v)) {
        volumeRef.current = v;
        setVolume(v);
        applyVolume(v);
      }
    }
    finish();
  }, [applyVolume]);

  /** Мост из s&box: #sbox-scseek=-500&n=… — сдвиг воспроизведения в мс (как TellKey влево/вправо). */
  const applyBridgeHashSeek = useCallback(() => {
    if (!window.location.hash.includes('sbox-scseek=')) return;

    const finish = () => {
      const { pathname, search } = window.location;
      window.history.replaceState(null, '', pathname + search);
    };

    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (!w) {
        if (n < 40) window.setTimeout(() => attempt(n + 1), 50);
        return;
      }
      const raw = window.location.hash.startsWith('#')
        ? window.location.hash.slice(1)
        : window.location.hash;
      const params = new URLSearchParams(raw);
      const seekStr = params.get('sbox-scseek');
      if (seekStr === null) {
        finish();
        return;
      }
      const delta = parseInt(seekStr, 10);
      if (Number.isNaN(delta) || delta === 0) {
        finish();
        return;
      }
      const runSeek = () => {
        if (typeof w.getPosition !== 'function') {
          finish();
          return;
        }
        try {
          w.getPosition((pos: number) => {
            const next = Math.max(0, pos + delta);
            try {
              if (typeof w.seekTo === 'function') w.seekTo(next);
              else if (typeof w.seek === 'function') w.seek(next);
            } catch {
              /* ignore */
            }
            finish();
          });
        } catch {
          finish();
        }
      };
      runSeek();
    };

    attempt(0);
  }, []);

  const bindWidget = useCallback(async () => {
    const el = iframeRef.current;
    if (!el || !playerUrl) return;
    try {
      await loadScApi();
      if (!window.SC?.Widget) {
        setError('SC.Widget not available');
        return;
      }
      const factory = window.SC.Widget;
      const widget = factory(el);
      widget.bind(factory.Events.READY, () => {
        widgetRef.current = widget;
        try { widget.setVolume(volumeRef.current); } catch { /* ignore */ }
        applyBridgeHashToggle();
        applyBridgeHashPause();
        applyBridgeHashSeek();
        applyBridgeHashNext();
        applyBridgeHashPrev();
        applyBridgeHashVolume();
      });
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }, [playerUrl, applyBridgeHashToggle, applyBridgeHashPause, applyBridgeHashSeek, applyBridgeHashNext, applyBridgeHashPrev, applyBridgeHashVolume]);

  useEffect(() => {
    if (!playerUrl) {
      setError('Missing ?player= URL (encoded w.soundcloud.com/player/...)');
      return;
    }
    setError(null);
  }, [playerUrl]);

  useEffect(() => {
    if (!playerUrl) return;

    const onHash = () => {
      applyBridgeHashToggle();
      applyBridgeHashPause();
      applyBridgeHashSeek();
      applyBridgeHashNext();
      applyBridgeHashPrev();
      applyBridgeHashVolume();
    };
    window.addEventListener('hashchange', onHash);
    return () => window.removeEventListener('hashchange', onHash);
  }, [playerUrl, applyBridgeHashToggle, applyBridgeHashPause, applyBridgeHashSeek, applyBridgeHashNext, applyBridgeHashPrev, applyBridgeHashVolume]);

  useEffect(() => {
    if (!playerUrl) return;

    const onKeyDown = (e: KeyboardEvent) => {
      if (e.ctrlKey || e.metaKey || e.altKey) return;
      const w = widgetRef.current;
      if (!w) return;

      if (e.code === 'Space') {
        e.preventDefault();
        try {
          w.toggle();
        } catch {
          /* ignore */
        }
        return;
      }

      if (e.code === 'ArrowRight' || e.code === 'KeyN') {
        e.preventDefault();
        try {
          w.next();
        } catch {
          /* next only works for multi-sound widgets */
        }
      }
    };

    window.addEventListener('keydown', onKeyDown, true);
    return () => window.removeEventListener('keydown', onKeyDown, true);
  }, [playerUrl]);

  if (!playerUrl) {
    return (
      <div style={{ padding: 12, color: '#f66', font: '12px sans-serif' }}>
        {error ?? 'No ?player= URL'}
      </div>
    );
  }

  const handleWheel = (e: React.WheelEvent) => {
    e.preventDefault();
    const delta = e.deltaY < 0 ? 5 : -5;
    const next = Math.max(0, Math.min(100, volumeRef.current + delta));
    volumeRef.current = next;
    setVolume(next);
    applyVolume(next);
  };

  return (
    <div style={{ width: '100%', height: '100%', margin: 0, padding: 0, overflow: 'hidden', display: 'flex', flexDirection: 'column' }}>
      {/* Volume bar — полоска над плеером, колесико мыши регулирует громкость */}
      <div
        onWheel={handleWheel}
        style={{ width: '100%', height: 7, flexShrink: 0, background: 'rgba(0,0,0,0.55)', cursor: 'ns-resize' }}
      >
        <div style={{ height: '100%', width: `${volume}%`, background: '#07de20', transition: 'width 0.07s linear' }} />
      </div>
      <iframe
        ref={iframeRef}
        id="sc-widget-embed"
        title="SoundCloud"
        src={playerUrl}
        allow="autoplay"
        style={{ border: 0, display: 'block', width: '100%', flex: 1, boxSizing: 'border-box' }}
        scrolling="no"
        onLoad={() => void bindWidget()}
      />
      {error ? (
        <div
          style={{
            position: 'absolute',
            bottom: 4,
            left: 4,
            right: 4,
            color: '#fa0',
            font: '11px sans-serif',
            pointerEvents: 'none',
          }}
        >
          {error}
        </div>
      ) : null}
    </div>
  );
}
