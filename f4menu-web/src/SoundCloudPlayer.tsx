import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * SoundCloud Widget API. https://developers.soundcloud.com/docs/api/html5-widget
 */
type ScSoundObject = {
  permalink_url?: string;
  title?: string;
  id?: number;
  [key: string]: unknown;
};

type ScEventData = {
  currentPosition: number;
  relativePosition: number;
  loadProgress: number;
};

type ScWidget = {
  bind: (event: unknown, listener: (data?: ScEventData) => void) => void;
  toggle: () => void;
  play: () => void;
  pause: () => void;
  next: () => void;
  prev: () => void;
  skip: (index: number) => void;
  setVolume: (volume: number) => void;
  getCurrentSound: (callback: (sound: ScSoundObject | null) => void) => void;
  isPaused?: (callback: (paused: boolean) => void) => void;
  getPosition?: (callback: (positionMs: number) => void) => void;
  seek?: (positionMs: number) => void;
  seekTo?: (positionMs: number) => void;
};

type ScWidgetFactory = ((el: HTMLIFrameElement) => ScWidget) & {
  Events: { READY: string; FINISH: string; PLAY: string; PAUSE: string; SEEK: string; [k: string]: string };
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
  const isMutedRef = useRef(false);
  const lastTrackUrlRef = useRef('');
  const lastPlayingRef = useRef(false);
  const lastConnectTimeRef = useRef(0);
  const lastMusicControlTimeRef = useRef(0);

  const applyEffectiveVolume = useCallback(() => {
    const w = widgetRef.current;
    if (!w) return;
    const v = Math.max(0, Math.min(100, Math.round(volumeRef.current)));
    try {
      w.setVolume(isMutedRef.current ? 0 : v);
    } catch {
      /* ignore */
    }
  }, []);

  // ── Wheel listener на контейнере ──
  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;
    const onWheel = (e: WheelEvent) => {
      e.preventDefault();
      const next = Math.max(0, Math.min(100, volumeRef.current + (e.deltaY < 0 ? 5 : -5)));
      volumeRef.current = next;
      setVolume(next);
      applyEffectiveVolume();
      document.title = 'SC_STATE:' + JSON.stringify({ playing: lastPlayingRef.current, volume: next });
    };
    el.addEventListener('wheel', onWheel, { passive: false });
    return () => el.removeEventListener('wheel', onWheel);
  }, [applyEffectiveVolume]);

  // ── Hash bridges ────────────────────────────────────────────────────────────

  const finish = () => {
    const { pathname, search } = window.location;
    window.history.replaceState(null, '', pathname + search);
  };

  const applyBridgeHashToggle = useCallback(() => {
    if (!window.location.hash.includes('sbox-sctoggle=')) return;
    const w = widgetRef.current;
    if (w) { try { w.toggle(); } catch { /* ignore */ } }
    finish();
  }, []);

  const applyBridgeHashPause = useCallback(() => {
    if (!window.location.hash.includes('sbox-scpause=')) return;
    const w = widgetRef.current;
    if (w) { try { w.pause(); } catch { /* ignore */ } }
    finish();
  }, []);

  const applyBridgeHashPlay = useCallback(() => {
    if (!window.location.hash.includes('sbox-scplay=')) return;
    const w = widgetRef.current;
    if (w) { try { w.play(); } catch { /* ignore */ } }
    finish();
  }, []);

  const applyBridgeHashPlayIfPaused = useCallback(() => {
    if (!window.location.hash.includes('sbox-scplayifpaused=')) return;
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

      // Force-emit SC_TRACK after a short delay so the 3D radio always knows the current track,
      // even if the PLAY event fired before getCurrentSound had a valid permalink_url.
      setTimeout(() => {
        try {
          w.getCurrentSound((sound) => {
            const trackUrl = sound?.permalink_url || '';
            if (!trackUrl) return;
            let playlistUrl = '';
            try { playlistUrl = new URL(playerUrl).searchParams.get('url') || ''; } catch { /* ignore */ }
            lastTrackUrlRef.current = trackUrl;
            const emitTrack = (currentTime: number) => {
              document.title = 'SC_TRACK:' + JSON.stringify({ trackUrl, playlistUrl, playing: true, volume: volumeRef.current, currentTime });
            };
            if (typeof w.getPosition === 'function') {
              try { w.getPosition((posMs: number) => emitTrack(posMs / 1000)); } catch { emitTrack(0); }
            } else {
              emitTrack(0);
            }
          });
        } catch { /* ignore */ }
      }, 600);
    }
    finish();
  }, [playerUrl]);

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

  const applyBridgeHashMute = useCallback(() => {
    if (!window.location.hash.includes('sbox-scmute=')) return;
    const raw = window.location.hash.startsWith('#') ? window.location.hash.slice(1) : window.location.hash;
    const muteStr = new URLSearchParams(raw).get('sbox-scmute');
    if (muteStr !== null) {
      const muted = muteStr === '1';
      isMutedRef.current = muted;
      applyEffectiveVolume();
    }
    finish();
  }, [applyEffectiveVolume]);

  const applyBridgeHashClientConnect = useCallback(() => {
    if (!window.location.hash.includes('sbox-scclientconnect=')) return;
    // Parse full fragment before finish() — other bridge handlers run after and would see an empty hash.
    const raw = window.location.hash.startsWith('#') ? window.location.hash.slice(1) : window.location.hash;
    const muteStr = new URLSearchParams(raw).get('sbox-scmute');
    if (muteStr !== null) {
      isMutedRef.current = muteStr === '1';
      applyEffectiveVolume();
    }
    lastConnectTimeRef.current = Date.now();
    finish();
  }, [applyEffectiveVolume]);

  const applyBridgeHashVolume = useCallback(() => {
    if (!window.location.hash.includes('sbox-scvolume=')) return;
    const raw = window.location.hash.startsWith('#') ? window.location.hash.slice(1) : window.location.hash;
    const volStr = new URLSearchParams(raw).get('sbox-scvolume');
    if (volStr !== null) {
      const v = Math.max(0, Math.min(100, parseInt(volStr, 10)));
      if (!Number.isNaN(v)) {
        volumeRef.current = v;
        setVolume(v);
        applyEffectiveVolume();
        document.title = 'SC_STATE:' + JSON.stringify({ playing: lastPlayingRef.current, volume: v });
      }
    }
    finish();
  }, [applyEffectiveVolume]);

  const applyBridgeHashSeek = useCallback(() => {
    if (!window.location.hash.includes('sbox-scseek=')) return;
    const w = widgetRef.current;
    if (!w) { finish(); return; }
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
      });
    } catch { /* ignore */ }
    finish();
  }, []);

  /** Absolute seek in milliseconds (e.g. 0 = start of track). Host: #sbox-scseekto=0&n=… */
  const applyBridgeHashSeekTo = useCallback(() => {
    if (!window.location.hash.includes('sbox-scseekto=')) return;
    const w = widgetRef.current;
    if (!w) { finish(); return; }
    const raw = window.location.hash.startsWith('#') ? window.location.hash.slice(1) : window.location.hash;
    const seekStr = new URLSearchParams(raw).get('sbox-scseekto');
    if (seekStr === null) { finish(); return; }
    const ms = parseInt(seekStr, 10);
    if (Number.isNaN(ms) || ms < 0) { finish(); return; }
    try {
      if (typeof w.seekTo === 'function') w.seekTo(ms);
      else if (typeof w.seek === 'function') w.seek(ms);
    } catch { /* ignore */ }
    finish();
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
        document.title = 'SC_READY'; // Emit ready signal for host
        applyEffectiveVolume();
        // Рандомный трек 1-10 (0-based: 0-9)
        try { widget.skip(Math.floor(Math.random() * 10)); } catch { /* ignore */ }

        // ── Event-driven sync to host ──
        widget.bind(factory.Events.PLAY, () => {
          lastPlayingRef.current = true;
          lastMusicControlTimeRef.current = Date.now(); // Обновляем при успешном PLAY

          // Emit play state immediately so the host knows we're playing even before getCurrentSound resolves.
          document.title = 'SC_STATE:' + JSON.stringify({ playing: true, volume: volumeRef.current });

          try {
            widget.getCurrentSound((sound) => {
              const trackUrl: string = sound?.permalink_url || '';
              let playlistUrl = '';
              try { playlistUrl = new URL(playerUrl).searchParams.get('url') || ''; } catch { /* ignore */ }
              if (trackUrl && trackUrl !== lastTrackUrlRef.current) {
                lastTrackUrlRef.current = trackUrl;
                const emitTrack = (currentTime: number) => {
                  document.title = 'SC_LOG:[WEB] Emit SC_TRACK, time=' + currentTime.toFixed(2);
                  document.title = 'SC_TRACK:' + JSON.stringify({ trackUrl, playlistUrl, playing: true, volume: volumeRef.current, currentTime });
                };
                if (typeof widget.getPosition === 'function') {
                  try { widget.getPosition((posMs: number) => emitTrack(posMs / 1000)); } catch { emitTrack(0); }
                } else {
                  emitTrack(0);
                }
              }
            });
          } catch { /* ignore */ }
        });

        widget.bind(factory.Events.SEEK, (data?: ScEventData) => {
          if (!data) return;
          const ct = data.currentPosition / 1000;
          document.title = 'SC_LOG:[WEB] Widget SEEK event fired, time=' + ct.toFixed(2);
          document.title = 'SC_SEEK:' + JSON.stringify({ currentTime: ct });
        });

        widget.bind(factory.Events.PAUSE, () => {
          const timeSinceConnect = Date.now() - lastConnectTimeRef.current;
          if (timeSinceConnect < 3000 && lastConnectTimeRef.current > 0 && lastPlayingRef.current) {
            document.title = 'SC_LOG:[WEB] Ignored PAUSE event (client connected recently). Auto-resuming in 50ms...'; // Trigger update
            setTimeout(() => {
              try { widget.play(); } catch { /* ignore */ }
            }, 50);
          } else {
            lastPlayingRef.current = false;
            document.title = 'SC_STATE:' + JSON.stringify({ playing: false, volume: volumeRef.current });
          }
        });

        // When a track ends / playlist advances, sync 3D radio (PLAY sometimes misses playlist auto-advance).
        const finishEv = factory.Events?.FINISH;
        if (typeof finishEv === 'string') widget.bind(finishEv, () => {
          setTimeout(() => {
            try {
              widget.getCurrentSound((sound) => {
                const trackUrl: string = sound?.permalink_url || '';
                let playlistUrl = '';
                try {
                  playlistUrl = new URL(playerUrl).searchParams.get('url') || '';
                } catch {
                  /* ignore */
                }
                if (!trackUrl) return;
                lastTrackUrlRef.current = trackUrl;
                const emitTrack = (currentTime: number) => {
                  document.title =
                    'SC_TRACK:' +
                    JSON.stringify({
                      trackUrl,
                      playlistUrl,
                      playing: true,
                      volume: volumeRef.current,
                      currentTime,
                    });
                };
                if (typeof widget.getPosition === 'function') {
                  try {
                    widget.getPosition((posMs: number) => emitTrack(posMs / 1000));
                  } catch {
                    emitTrack(0);
                  }
                } else {
                  emitTrack(0);
                }
              });
            } catch {
              /* ignore */
            }
          }, 120);
        });

        applyBridgeHashClientConnect();
        applyBridgeHashToggle();
        applyBridgeHashPause();
        applyBridgeHashPlay();
        applyBridgeHashPlayIfPaused();
        applyBridgeHashSeek();
        applyBridgeHashSeekTo();
        applyBridgeHashNext();
        applyBridgeHashPrev();
        applyBridgeHashVolume();
        applyBridgeHashMute();
      });
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }, [playerUrl, applyBridgeHashClientConnect, applyBridgeHashToggle, applyBridgeHashPause, applyBridgeHashPlay, applyBridgeHashPlayIfPaused, applyBridgeHashSeek, applyBridgeHashSeekTo, applyBridgeHashNext, applyBridgeHashPrev, applyBridgeHashVolume, applyBridgeHashMute, applyEffectiveVolume]);

  // ── Effects ─────────────────────────────────────────────────────────────────

  useEffect(() => {
    if (!playerUrl) { setError('Missing ?player= URL (encoded w.soundcloud.com/player/...)'); return; }
    setError(null);
  }, [playerUrl]);

  useEffect(() => {
    if (!playerUrl) return;
    const onHash = () => {
      applyBridgeHashClientConnect();
      applyBridgeHashToggle();
      applyBridgeHashPause();
      applyBridgeHashPlay();
      applyBridgeHashPlayIfPaused();
      applyBridgeHashSeek();
      applyBridgeHashSeekTo();
      applyBridgeHashNext();
      applyBridgeHashPrev();
      applyBridgeHashVolume();
      applyBridgeHashMute();
    };
    window.addEventListener('hashchange', onHash);
    return () => window.removeEventListener('hashchange', onHash);
  }, [playerUrl, applyBridgeHashClientConnect, applyBridgeHashToggle, applyBridgeHashPause, applyBridgeHashPlay, applyBridgeHashPlayIfPaused, applyBridgeHashSeek, applyBridgeHashSeekTo, applyBridgeHashNext, applyBridgeHashPrev, applyBridgeHashVolume, applyBridgeHashMute]);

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
      style={{ width: '100%', height: '100%', margin: 0, padding: 0, overflow: 'hidden', display: 'flex', flexDirection: 'column', position: 'relative' }}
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
 
