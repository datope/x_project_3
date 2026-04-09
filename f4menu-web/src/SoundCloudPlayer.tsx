import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * SoundCloud Widget API. https://developers.soundcloud.com/docs/api/html5-widget
 * skip(index) — переход на трек по 0-based индексу.
 */
type ScWidget = {
  bind: (event: unknown, listener: () => void) => void;
  toggle: () => void;
  play: () => void;
  pause: () => void;
  next: () => void;
  prev: () => void;
  skip: (index: number) => void;
  setVolume: (volume: number) => void;
  isPaused?: (callback: (paused: boolean) => void) => void;
  getPosition?: (callback: (positionMs: number) => void) => void;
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
    if (window.SC?.Widget) { resolve(); return; }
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
  const playerUrl = new URLSearchParams(window.location.search).get('player')?.trim() ?? '';

  const iframeRef = useRef<HTMLIFrameElement>(null);
  const containerRef = useRef<HTMLDivElement>(null);
  const widgetRef = useRef<ScWidget | null>(null);
  const [error, setError] = useState<string | null>(null);

  const VOLUME_DEFAULT = 10;
  const [volume, setVolume] = useState(VOLUME_DEFAULT);
  const volumeRef = useRef(VOLUME_DEFAULT);
  const reportedVolumeRef = useRef(VOLUME_DEFAULT);

  const applyVolume = useCallback((v: number) => {
    // We only use the react player as a UI controller.
    // Real volume is sent via SC_SYNC.
    const w = widgetRef.current;
    if (!w) return;
    try { w.setVolume(0); } catch { /* ignore */ }
  }, []);

  // ── Wheel listener на контейнере (passive:false чтобы preventDefault работал) ──
  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;
    const onWheel = (e: WheelEvent) => {
      e.preventDefault();
      const next = Math.max(0, Math.min(100, volumeRef.current + (e.deltaY < 0 ? 5 : -5)));
      volumeRef.current = next;
      setVolume(next);
      applyVolume(next);
    };
    el.addEventListener('wheel', onWheel, { passive: false });
    return () => el.removeEventListener('wheel', onWheel);
  }, [applyVolume]);

  // ── Hash bridges ────────────────────────────────────────────────────────────

  const finish = () => {
    const { pathname, search } = window.location;
    window.history.replaceState(null, '', pathname + search);
  };

  const applyBridgeHashToggle = useCallback(() => {
    if (!window.location.hash.includes('sbox-sctoggle=')) return;
    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (w) { try { w.toggle(); } catch { /* ignore */ } finish(); return; }
      if (n < 40) window.setTimeout(() => attempt(n + 1), 50); else finish();
    };
    attempt(0);
  }, []);

  const applyBridgeHashPause = useCallback(() => {
    if (!window.location.hash.includes('sbox-scpause=')) return;
    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (w) { try { w.pause(); } catch { /* ignore */ } finish(); return; }
      if (n < 40) window.setTimeout(() => attempt(n + 1), 50); else finish();
    };
    attempt(0);
  }, []);

  const applyBridgeHashPlay = useCallback(() => {
    if (!window.location.hash.includes('sbox-scplay=')) return;
    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (w) { try { w.play(); } catch { /* ignore */ } finish(); return; }
      if (n < 40) window.setTimeout(() => attempt(n + 1), 50); else finish();
    };
    attempt(0);
  }, []);

  const applyBridgeHashPlayIfPaused = useCallback(() => {
    if (!window.location.hash.includes('sbox-scplayifpaused=')) return;
    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (w) {
        try {
          if (w.isPaused) {
            w.isPaused((paused: boolean) => {
              if (paused) { try { w.toggle(); } catch { /* ignore */ } }
            });
          } else {
            // isPaused not available on this widget version — toggle unconditionally
            w.toggle();
          }
        } catch { /* ignore */ }
        finish();
        return;
      }
      if (n < 40) window.setTimeout(() => attempt(n + 1), 50); else finish();
    };
    attempt(0);
  }, []);

  const applyBridgeHashNext = useCallback(() => {
    if (!window.location.hash.includes('sbox-scnext=')) return;
    const w = widgetRef.current;
    if (w) { try { w.next(); } catch { /* ignore */ } }
    finish();
  }, []);

  const applyBridgeHashPrev = useCallback(() => {
    if (!window.location.hash.includes('sbox-scprev=')) return;
    const w = widgetRef.current;
    if (w) { try { w.prev(); } catch { /* ignore */ } }
    finish();
  }, []);

  const applyBridgeHashVolume = useCallback(() => {
    if (!window.location.hash.includes('sbox-scvolume=')) return;
    const raw = window.location.hash.startsWith('#') ? window.location.hash.slice(1) : window.location.hash;
    const volStr = new URLSearchParams(raw).get('sbox-scvolume');
    if (volStr !== null) {
      const v = Math.max(0, Math.min(100, parseInt(volStr, 10)));
      if (!Number.isNaN(v)) { volumeRef.current = v; setVolume(v); applyVolume(v); }
    }
    finish();
  }, [applyVolume]);

  const applyBridgeHashSeek = useCallback(() => {
    if (!window.location.hash.includes('sbox-scseek=')) return;
    const attempt = (n: number) => {
      const w = widgetRef.current;
      if (!w) { if (n < 40) window.setTimeout(() => attempt(n + 1), 50); else finish(); return; }
      const raw = window.location.hash.startsWith('#') ? window.location.hash.slice(1) : window.location.hash;
      const seekStr = new URLSearchParams(raw).get('sbox-scseek');
      if (seekStr === null) { finish(); return; }
      const delta = parseInt(seekStr, 10);
      if (Number.isNaN(delta) || delta === 0) { finish(); return; }
      if (typeof w.getPosition !== 'function') { finish(); return; }
      try {
        w.getPosition((pos: number) => {
          const next = Math.max(0, pos + delta);
          try {
            if (typeof w.seekTo === 'function') w.seekTo(next);
            else if (typeof w.seek === 'function') w.seek(next);
          } catch { /* ignore */ }
          finish();
        });
      } catch { finish(); }
    };
    attempt(0);
  }, []);

  // ── bindWidget ──────────────────────────────────────────────────────────────

  const bindWidget = useCallback(async () => {
    const el = iframeRef.current;
    if (!el || !playerUrl) return;
    try {
      await loadScApi();
      if (!window.SC?.Widget) { setError('SC.Widget not available'); return; }
      const factory = window.SC.Widget;
      const widget = factory(el);
      widget.bind(factory.Events.READY, () => {
        widgetRef.current = widget;
        try { widget.setVolume(volumeRef.current); } catch { /* ignore */ }
        // Рандомный трек 1-10 (0-based: 0-9)
        try { widget.skip(Math.floor(Math.random() * 10)); } catch { /* ignore */ }
        applyBridgeHashToggle();
        applyBridgeHashPause();
        applyBridgeHashPlay();
        applyBridgeHashPlayIfPaused();
        applyBridgeHashSeek();
        applyBridgeHashNext();
        applyBridgeHashPrev();
        applyBridgeHashVolume();
      });
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }, [playerUrl, applyBridgeHashToggle, applyBridgeHashPause, applyBridgeHashPlay, applyBridgeHashPlayIfPaused, applyBridgeHashSeek, applyBridgeHashNext, applyBridgeHashPrev, applyBridgeHashVolume]);

  // ── Sync State to Host ──
  const stateRef = useRef({ url: '', playing: false, volume: 10, time: 0 });
  const timeTrackerRef = useRef({ realTime: 0, posTime: 0 });

  const syncStateToHost = useCallback(() => {
    const w = widgetRef.current;
    if (!w) return;

    try {
      w.isPaused?.((paused: boolean) => {
        (w as any).getCurrentSound?.((sound: any) => {
          w.getPosition?.((posMs: number) => {
            const playing = !paused;
            const url = sound?.permalink_url || '';
            const posSec = posMs / 1000;
            const volume = reportedVolumeRef.current;

            const now = Date.now();
            const last = timeTrackerRef.current;
            const timeDiff = (now - last.realTime) / 1000;
            
            let isSeek = false;
            if (last.realTime !== 0) {
              const expectedPos = last.posTime + (stateRef.current.playing ? timeDiff : 0);
              if (Math.abs(expectedPos - posSec) > 2.0) {
                isSeek = true;
              }
            }

            timeTrackerRef.current = { realTime: now, posTime: posSec };

            const s = stateRef.current;
            let changed = false;
            
            // Если ссылка пустая (только загрузился виджет) - не шлем фигню
            if (url && (s.url !== url || s.playing !== playing || s.volume !== volume || isSeek)) {
              changed = true;
              s.url = url;
              s.playing = playing;
              s.volume = volume;
              s.time = posSec;
            }

            if (changed) {
              const str = "SC_SYNC:" + JSON.stringify(s);
              document.title = str;
            }
            
            // FORCING WIDGET VOLUME TO 0 (3D ONLY AUDIO)
            try { w.setVolume(0); } catch {}
          });
        });
      });
    } catch { /* ignore */ }
  }, []);

  useEffect(() => {
    if (!playerUrl) return;
    const timer = window.setTimeout(() => {
      if (reportedVolumeRef.current === volumeRef.current) return;
      reportedVolumeRef.current = volumeRef.current;
      syncStateToHost();
    }, 1000);
    return () => window.clearTimeout(timer);
  }, [playerUrl, volume, syncStateToHost]);

  useEffect(() => {
    if (!playerUrl) return;
    const timer = setInterval(() => {
      syncStateToHost();
    }, 1000);
    return () => clearInterval(timer);
  }, [playerUrl, syncStateToHost]);

  // ── Effects ─────────────────────────────────────────────────────────────────

  useEffect(() => {
    if (!playerUrl) { setError('Missing ?player= URL (encoded w.soundcloud.com/player/...)'); return; }
    setError(null);
  }, [playerUrl]);

  useEffect(() => {
    if (!playerUrl) return;
    const onHash = () => {
      applyBridgeHashToggle();
      applyBridgeHashPause();
      applyBridgeHashPlay();
      applyBridgeHashPlayIfPaused();
      applyBridgeHashSeek();
      applyBridgeHashNext();
      applyBridgeHashPrev();
      applyBridgeHashVolume();
    };
    window.addEventListener('hashchange', onHash);
    return () => window.removeEventListener('hashchange', onHash);
  }, [playerUrl, applyBridgeHashToggle, applyBridgeHashPause, applyBridgeHashPlay, applyBridgeHashPlayIfPaused, applyBridgeHashSeek, applyBridgeHashNext, applyBridgeHashPrev, applyBridgeHashVolume]);

  useEffect(() => {
    if (!playerUrl) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.ctrlKey || e.metaKey || e.altKey) return;
      const w = widgetRef.current;
      if (!w) return;
      if (e.code === 'Space') { e.preventDefault(); try { w.toggle(); } catch { /* ignore */ } return; }
      if (e.code === 'ArrowLeft') { e.preventDefault(); try { w.prev(); } catch { /* ignore */ } return; }
      if (e.code === 'ArrowRight' || e.code === 'KeyN') { e.preventDefault(); try { w.next(); } catch { /* ignore */ } }
    };
    window.addEventListener('keydown', onKeyDown, true);
    return () => window.removeEventListener('keydown', onKeyDown, true);
  }, [playerUrl]);

  // ── Render ──────────────────────────────────────────────────────────────────

  if (!playerUrl) {
    return <div style={{ padding: 12, color: '#f66', font: '12px sans-serif' }}>{error ?? 'No ?player= URL'}</div>;
  }

  return (
    <div
      ref={containerRef}
      style={{ width: '100%', height: '100%', margin: 0, padding: 0, overflow: 'hidden', display: 'flex', flexDirection: 'column' }}
    >
      <div style={{ width: '100%', height: 8, flexShrink: 0, background: 'rgba(0,0,0,0.55)', cursor: 'ns-resize' }}>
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
        <div style={{ position: 'absolute', bottom: 4, left: 4, right: 4, color: '#fa0', font: '11px sans-serif', pointerEvents: 'none' }}>
          {error}
        </div>
      ) : null}
    </div>
  );
}
