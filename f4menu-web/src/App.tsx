import { useState, useEffect } from 'react';
import SoundCloudPlayer from './SoundCloudPlayer';
import ProxyTest from './ProxyTest';
// v1.0.3 - reactive ratings
import {
  Text,
  Group,
  ScrollArea,
  Table,
  Button,
  Paper,
  Badge,
  SimpleGrid,
  Stack,
  Box,
  Title,
  ActionIcon,
  Collapse,
  Tooltip,
} from '@mantine/core';
import {
  IconTrophy,
  IconSettings,
  IconCreditCard,
  IconBrandDiscord,
  IconBrandTelegram,
  IconBriefcase,
  IconClock,
  IconX,
} from '@tabler/icons-react';

type Language = 'ru' | 'en' | 'fr';
type NavigationTab = 'jobs' | 'leaderboards' | 'settings' | 'donate' | 'socials';
type JobId = 'public-servant' | 'police-officer' | 'gangster' | 'homeless' | 'medic' | 'citizen';
type Rank = 'player' | 'admin' | 'superadmin';

const jobs = [
  { id: 'public-servant', salary: '$45', color: 'blue' },
  { id: 'police-officer', salary: '$75', color: 'indigo' },
  { id: 'gangster', salary: '$0', color: 'red' },
  { id: 'homeless', salary: '$5', color: 'gray' },
  { id: 'medic', salary: '$60', color: 'teal' },
  { id: 'citizen', salary: '$20', color: 'green' },
] as const satisfies ReadonlyArray<{ id: JobId; salary: string; color: string }>;

const navLinks = [
  { icon: IconBriefcase, id: 'jobs' },
  { icon: IconTrophy, id: 'leaderboards' },
  { icon: IconSettings, id: 'settings' },
  { icon: IconCreditCard, id: 'donate' },
  { icon: IconBrandDiscord, id: 'socials' },
] as const satisfies ReadonlyArray<{ icon: typeof IconBriefcase; id: NavigationTab }>;

const languageOptions = [
  { id: 'ru', label: 'RU', emoji: '🇷🇺' },
  { id: 'en', label: 'EN', emoji: '🇬🇧' },
  { id: 'fr', label: 'FR', emoji: '🇫🇷' },
] as const satisfies ReadonlyArray<{ id: Language; label: string; emoji: string }>;

const translations = {
  ru: {
    nav: {
      jobs: 'Работы',
      leaderboards: 'Лидеры',
      settings: 'Настройки',
      donate: 'Премиум',
      socials: 'Соцсети',
    },
    jobsTitle: 'Доступные работы',
    leaderboardsTitle: 'Лидеры сервера',
    topPlaytime: 'Топ по времени',
    table: {
      player: 'Игрок',
      time: 'Время',
      rank: 'Статус',
    },
    settingsTitle: 'Настройки',
    languageTitle: 'Язык интерфейса',
    languageDescription: 'Выбери язык для всех надписей в F4 menu.',
    settingsPlaceholderTitle: 'Остальные настройки скоро появятся',
    settingsPlaceholderDescription: 'Пока что здесь доступно только переключение языка интерфейса.',
    premiumTitle: 'Премиум статус',
    premiumPlan: 'ПРЕМИУМ АККАУНТ',
    premiumDescription: 'Эксклюзивные VIP работы, двойные ежедневные награды и специальный значок в чате!',
    premiumUnavailable: 'Сейчас недоступно',
    socialsTitle: 'Сообщество и соцсети',
    discordTitle: 'Наш Discord',
    discordDescription: 'Ежедневные новости, розыгрыши и активности сообщества.',
    discordButton: 'Открыть ссылку',
    telegramTitle: 'Telegram канал',
    telegramDescription: 'Быстрые новости и важные объявления.',
    telegramButton: 'Подписаться',
    selectJob: 'Выбрать',
    statusPerMinute: '/ мин',
    ranks: {
      player: 'Игрок',
      admin: 'Админ',
      superadmin: 'Суперадмин',
    },
    menuLabel: 'F4 MENU',
  },
  en: {
    nav: {
      jobs: 'Jobs',
      leaderboards: 'Leaderboards',
      settings: 'Settings',
      donate: 'Premium',
      socials: 'Socials',
    },
    jobsTitle: 'Available Jobs',
    leaderboardsTitle: 'Server Leaderboards',
    topPlaytime: 'Top Playtime',
    table: {
      player: 'Player',
      time: 'Time',
      rank: 'Rank',
    },
    settingsTitle: 'Settings',
    languageTitle: 'Interface Language',
    languageDescription: 'Choose the language for all F4 menu labels.',
    settingsPlaceholderTitle: 'More settings are coming soon',
    settingsPlaceholderDescription: 'Right now only the interface language switcher is available here.',
    premiumTitle: 'Premium Status',
    premiumPlan: 'PREMIUM MEMBER',
    premiumDescription: 'Exclusive VIP jobs, double daily rewards, and a special chat badge!',
    premiumUnavailable: 'Currently Unavailable',
    socialsTitle: 'Community & Socials',
    discordTitle: 'Join Discord',
    discordDescription: 'Daily updates, giveaways and community events.',
    discordButton: 'Open Link',
    telegramTitle: 'Telegram Channel',
    telegramDescription: 'Quick news and important alerts.',
    telegramButton: 'Subscribe',
    selectJob: 'Select',
    statusPerMinute: '/ min',
    ranks: {
      player: 'Player',
      admin: 'Admin',
      superadmin: 'Superadmin',
    },
    menuLabel: 'F4 MENU',
  },
  fr: {
    nav: {
      jobs: 'Metiers',
      leaderboards: 'Classements',
      settings: 'Parametres',
      donate: 'Premium',
      socials: 'Reseaux',
    },
    jobsTitle: 'Metiers disponibles',
    leaderboardsTitle: 'Classements du serveur',
    topPlaytime: 'Top temps de jeu',
    table: {
      player: 'Joueur',
      time: 'Temps',
      rank: 'Rang',
    },
    settingsTitle: 'Parametres',
    languageTitle: 'Langue de l interface',
    languageDescription: 'Choisis la langue de toutes les inscriptions du menu F4.',
    settingsPlaceholderTitle: 'D autres parametres arrivent bientot',
    settingsPlaceholderDescription: 'Pour le moment seul le changement de langue de l interface est disponible ici.',
    premiumTitle: 'Statut Premium',
    premiumPlan: 'MEMBRE PREMIUM',
    premiumDescription: 'Metiers VIP exclusifs, recompenses quotidiennes doublees et badge special dans le chat !',
    premiumUnavailable: 'Indisponible pour le moment',
    socialsTitle: 'Communaute et reseaux',
    discordTitle: 'Rejoindre Discord',
    discordDescription: 'Actus quotidiennes, cadeaux et evenements communautaires.',
    discordButton: 'Ouvrir le lien',
    telegramTitle: 'Canal Telegram',
    telegramDescription: 'Nouvelles rapides et alertes importantes.',
    telegramButton: 'S abonner',
    selectJob: 'Choisir',
    statusPerMinute: '/ min',
    ranks: {
      player: 'Joueur',
      admin: 'Admin',
      superadmin: 'Superadmin',
    },
    menuLabel: 'F4 MENU',
  },
} as const satisfies Record<Language, {
  nav: Record<NavigationTab, string>;
  jobsTitle: string;
  leaderboardsTitle: string;
  topPlaytime: string;
  table: { player: string; time: string; rank: string };
  settingsTitle: string;
  languageTitle: string;
  languageDescription: string;
  settingsPlaceholderTitle: string;
  settingsPlaceholderDescription: string;
  premiumTitle: string;
  premiumPlan: string;
  premiumDescription: string;
  premiumUnavailable: string;
  socialsTitle: string;
  discordTitle: string;
  discordDescription: string;
  discordButton: string;
  telegramTitle: string;
  telegramDescription: string;
  telegramButton: string;
  selectJob: string;
  statusPerMinute: string;
  ranks: Record<Rank, string>;
  menuLabel: string;
}>;

const jobTranslations = {
  ru: {
    'public-servant': { name: 'Госслужащий', desc: 'Работа на благо сообщества.' },
    'police-officer': { name: 'Полицейский', desc: 'Следит за порядком и защищает город.' },
    gangster: { name: 'Гангстер', desc: 'Живет по уличным правилам.' },
    homeless: { name: 'Бездомный', desc: 'Свободная жизнь, но без удобств.' },
    medic: { name: 'Медик', desc: 'Спасает жизни и помогает людям.' },
    citizen: { name: 'Гражданин', desc: 'Обычный житель города.' },
  },
  en: {
    'public-servant': { name: 'Public Servant', desc: 'Working for the community.' },
    'police-officer': { name: 'Police Officer', desc: 'Enforce the law and protect the city.' },
    gangster: { name: 'Gangster', desc: 'Lives by the rules of the street.' },
    homeless: { name: 'Homeless', desc: 'Living free, but without comfort.' },
    medic: { name: 'Medic', desc: 'Saves lives and helps people.' },
    citizen: { name: 'Citizen', desc: 'Just a normal resident of the city.' },
  },
  fr: {
    'public-servant': { name: 'Fonctionnaire', desc: 'Travaille pour la communaute.' },
    'police-officer': { name: 'Policier', desc: 'Fait respecter la loi et protege la ville.' },
    gangster: { name: 'Gangster', desc: 'Vit selon les regles de la rue.' },
    homeless: { name: 'Sans abri', desc: 'Une vie libre, mais sans confort.' },
    medic: { name: 'Medecin', desc: 'Sauve des vies et aide les gens.' },
    citizen: { name: 'Citoyen', desc: 'Un habitant ordinaire de la ville.' },
  },
} as const satisfies Record<Language, Record<JobId, { name: string; desc: string }>>;

function handleClose() {
  window.location.hash = 'sbox-close';
}

interface MenuUserPayload {
  name?: string;
  steamId?: string;
  steamid?: string;
  rank?: string;
  avatarUrl?: string;
}

interface LeaderboardEntryPayload {
  name?: string;
  steamId?: string;
  steamid?: string;
  rank?: string;
  hours?: string;
  avatarUrl?: string;
}

interface MenuUser {
  name: string;
  steamId: string;
  rank: string;
  avatarUrl: string;
}

interface LeaderboardEntry {
  name: string;
  steamId: string;
  rank: string;
  hours: string;
  avatarUrl: string;
}

function isLanguage(value: string | null): value is Language {
  return value === 'ru' || value === 'en' || value === 'fr';
}

function readInitialLanguage(): Language {
  const storedLanguage = window.localStorage.getItem('f4menu-language');
  return isLanguage(storedLanguage) ? storedLanguage : 'en';
}

const fallbackUser: MenuUser = {
  name: 'Player',
  steamId: '0',
  rank: 'player',
  avatarUrl: '',
};

interface F4MenuPayload {
  user?: MenuUserPayload;
  leaderboard?: LeaderboardEntryPayload[];
  // Scoreboard fields
  serverName?: string;
  maxPlayers?: number;
  /** Fully logged-on; preferred over players.length for the header slot count. */
  activePlayers?: number;
  connectingPlayers?: number;
  players?: ScoreboardPlayer[];
  localUser?: {
    isAdmin: boolean;
  };
}

interface ScoreboardPlayer {
  name: string;
  steamId: string;
  rank: string;
  avatarUrl: string;
  playtime: string;
  kills: number;
  deaths: number;
  ping: number;
  isMe: boolean;
  myRatings: string[];
  ratings: PlayerRatings;
}

interface PlayerRatings {
  love: number;
  funny: number;
  cool: number;
  shitty: number;
  gay: number;
}

const RATING_EMOJIS: Record<keyof PlayerRatings, { emoji: string; color: string; label: string }> = {
  love: { emoji: '❤️', color: 'red', label: 'love' },
  funny: { emoji: '😂', color: 'yellow', label: 'funny' },
  cool: { emoji: '😎', color: 'blue', label: 'cool' },
  shitty: { emoji: '💩', color: 'orange', label: 'shitty' },
  gay: { emoji: '🏳️‍🌈', color: 'pink', label: 'gay' },
};

function readInitialPayload(): F4MenuPayload {
  const rawPayload = new URLSearchParams(window.location.search).get('data');
  if (!rawPayload) return {};

  try {
    return JSON.parse(rawPayload) as F4MenuPayload;
  } catch {
    return {};
  }
}

function handleGiveRating(steamId: string, ratingType: string) {
  // Use hash for messaging to C#
  window.location.hash = `rating=${steamId}|${ratingType}`;
}

function handleAdminAction(steamId: string, action: string) {
  // Use hash for messaging to C# for admin commands
  window.location.hash = `admin=${steamId}|${action}`;
}

function Scoreboard({ data }: { data: F4MenuPayload }) {
  // Persist expanded state across URL refreshes
  const [expandedPlayer, setExpandedPlayer] = useState<string | null>(() => {
    return window.localStorage.getItem('sb_expanded_player');
  });

  // Local state for pending rating changes to enable robust optimistic updates
  const [pendingRatings, setPendingRatings] = useState<Record<string, Record<string, { intent: 'on' | 'off'; timestamp: number }>>>(() => {
    const saved = window.localStorage.getItem('sb_pending_ratings');
    try {
      return saved ? JSON.parse(saved) : {};
    } catch {
      return {};
    }
  });

  // Save pending ratings to localStorage whenever they change
  useEffect(() => {
    window.localStorage.setItem('sb_pending_ratings', JSON.stringify(pendingRatings));
  }, [pendingRatings]);

  // Clean up pending ratings when backend data matches our intent (after a 3s delay)
  useEffect(() => {
    if (!data.players) return;

    const now = Date.now();
    const SYNC_DELAY_MS = 3000;

    setPendingRatings(prev => {
      const next = { ...prev };
      let changed = false;

      data.players?.forEach(player => {
        const playerPending = next[player.steamId];
        if (!playerPending) return;

        Object.entries(playerPending).forEach(([type, { intent, timestamp }]) => {
          // If 3 seconds have passed, we can start checking if backend matches
          if (now - timestamp > SYNC_DELAY_MS) {
            const hasRatingInBackend = player.myRatings?.includes(type);
            const isConfirmed = (intent === 'on' && hasRatingInBackend) || (intent === 'off' && !hasRatingInBackend);
            
            // If backend is confirmed OR it's very old (e.g. 10s), remove pending
            if (isConfirmed || (now - timestamp > 10000)) {
              const { [type]: _, ...rest } = next[player.steamId];
              if (Object.keys(rest).length === 0) {
                delete next[player.steamId];
              } else {
                next[player.steamId] = rest as Record<string, { intent: 'on' | 'off'; timestamp: number }>;
              }
              changed = true;
            }
          }
        });
      });

      return changed ? next : prev;
    });
  }, [data.players]);

  if (!data.players) return <Box p="xl" c="white">No player data available.</Box>;

  const isAdmin = data.localUser?.isAdmin ?? false;

  const handleToggleExpand = (steamId: string) => {
    const nextValue = expandedPlayer === steamId ? null : steamId;
    setExpandedPlayer(nextValue);
    if (nextValue) {
      window.localStorage.setItem('sb_expanded_player', nextValue);
    } else {
      window.localStorage.removeItem('sb_expanded_player');
    }
  };

  const handleOpenProfile = (steamId: string) => {
    window.location.hash = `profile=${steamId}`;
  };

  const handleRatingClick = (steamId: string, ratingType: keyof PlayerRatings) => {
    const player = data.players?.find(p => p.steamId === steamId);
    if (!player) return;

    const hasInBackend = player.myRatings?.includes(ratingType);
    const existingPending = pendingRatings[steamId]?.[ratingType];
    
    // Determine the next intent: 
    // If there's an existing pending change, toggle it. 
    // Otherwise, toggle based on the backend state.
    const currentIntent = existingPending ? existingPending.intent : (hasInBackend ? 'on' : 'off');
    const nextIntent = currentIntent === 'on' ? 'off' : 'on';

    // 1. Update optimistic pending change with fresh timestamp
    setPendingRatings(prev => ({
      ...prev,
      [steamId]: {
        ...(prev[steamId] || {}),
        [ratingType]: { intent: nextIntent, timestamp: Date.now() }
      }
    }));

    // 2. Send to C#
    handleGiveRating(steamId, ratingType);
  };

  // Sorting: Local user and Dummy (999999) always on top, then by kills
  const sortedPlayers = [...data.players].sort((a, b) => {
    const isSpecialA = a.isMe || a.steamId === '999999';
    const isSpecialB = b.isMe || b.steamId === '999999';
    if (isSpecialA && !isSpecialB) return -1;
    if (!isSpecialA && isSpecialB) return 1;
    return b.kills - a.kills;
  });

  return (
    <Box
      style={{
        width: '100vw',
        height: '100vh',
        background: 'rgba(0,0,0,0.5)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        padding: '20px',
      }}
    >
      <Paper
        bg="rgba(10, 20, 30, 0.85)"
        shadow="xl"
        p="0"
        radius="lg"
        style={{
          width: '1000px',
          maxWidth: '95%',
          maxHeight: '90vh',
          display: 'flex',
          flexDirection: 'column',
          border: '1px solid rgba(255, 255, 255, 0.1)',
          overflow: 'hidden',
          boxShadow: '0 25px 60px rgba(0,0,0,0.8)',
        }}
      >
        {/* Header */}
        <Box p="md" style={{ background: 'rgba(0, 0, 0, 0.4)', borderBottom: '1px solid rgba(255, 255, 255, 0.1)' }}>
          <Group justify="space-between">
            <Box>
              <Title order={3} style={{ color: '#07de20', textTransform: 'uppercase', letterSpacing: 2, fontWeight: 700 }}>
                {data.serverName || 'X PROJECT SERVER'}
              </Title>
              <Text size="xs" c="dimmed" style={{ letterSpacing: 1 }}>
                {(data.activePlayers ?? data.players?.length ?? 0)} / {data.maxPlayers || 0} PLAYERS ONLINE
              </Text>
              {(data.connectingPlayers ?? 0) > 0 && (
                <Text size="xs" fw={600} c="yellow.6" style={{ letterSpacing: 1 }}>
                  {data.connectingPlayers} CONNECTING
                </Text>
              )}
            </Box>
          </Group>
        </Box>

        {/* Column Headers */}
        <Box p="xs" style={{ background: 'rgba(0, 0, 0, 0.2)', borderBottom: '1px solid rgba(255, 255, 255, 0.05)' }}>
          <Group px="md" gap="sm">
            <Box style={{ width: 40 }} /> {/* Avatar spacer */}
            <Text size="xs" fw={900} c="dimmed" style={{ flex: 1, letterSpacing: 1 }}>NAME</Text>
            <Box style={{ display: 'flex', gap: 0 }}>
              <Text size="xs" fw={500} c="dimmed" w={80} ta="center" style={{ letterSpacing: 1 }}>MONEY</Text>
              <Text size="xs" fw={500} c="dimmed" w={140} ta="center" style={{ letterSpacing: 1 }}>JOB</Text>
              <Text size="xs" fw={500} c="dimmed" w={80} ta="center" style={{ letterSpacing: 1 }}>TIME</Text>
              <Text size="xs" fw={500} c="dimmed" w={70} ta="center" style={{ letterSpacing: 1 }}>KILLS</Text>
              <Text size="xs" fw={500} c="dimmed" w={70} ta="center" style={{ letterSpacing: 1 }}>DEATHS</Text>
              <Text size="xs" fw={500} c="dimmed" w={70} ta="center" style={{ letterSpacing: 1 }}>PING</Text>
            </Box>
          </Group>
        </Box>

        {/* Player List */}
        <ScrollArea h={600} p="xs" type="scroll">
          <Stack gap={0}>
            {sortedPlayers.map((player) => {
              const isExpanded = expandedPlayer === player.steamId;
              
              // Helper to get real count and if rated by me
              const getRatingInfo = (type: keyof PlayerRatings) => {
                const backendCount = player.ratings[type] || 0;
                const hasInBackend = player.myRatings?.includes(type);
                const pending = pendingRatings[player.steamId]?.[type];

                // If no pending change, use backend data
                if (!pending) {
                  return { count: backendCount, isRatedByMe: hasInBackend };
                }

                const { intent, timestamp } = pending;
                const now = Date.now();
                const SYNC_DELAY_MS = 3000;

                // Within the 3s window, strictly rely on our intent
                if (now - timestamp < SYNC_DELAY_MS) {
                  const isMeNow = intent === 'on';
                  // Adjust count based on what it was in backend when we clicked
                  let count = backendCount;
                  if (intent === 'on' && !hasInBackend) count += 1;
                  if (intent === 'off' && hasInBackend) count = Math.max(0, count - 1);
                  return { count, isRatedByMe: isMeNow };
                }

                // After 3s, we start blending or let the cleanup effect handle it
                let displayedCount = backendCount;
                let isRatedByMe = hasInBackend;

                if (intent === 'on' && !hasInBackend) {
                  displayedCount = backendCount + 1;
                  isRatedByMe = true;
                } else if (intent === 'off' && hasInBackend) {
                  displayedCount = Math.max(0, backendCount - 1);
                  isRatedByMe = false;
                }

                return { count: displayedCount, isRatedByMe };
              };

              return (
                <Box key={player.steamId} mb={4}>
                  <Paper
                    p={0}
                    radius="sm"
                    bg={player.isMe ? 'rgba(56, 72, 90, 0.6)' : 'rgba(255, 255, 255, 0.05)'}
                    style={{
                      cursor: 'pointer',
                      border: player.isMe ? '1px solid rgba(100, 120, 140, 0.4)' : '1px solid rgba(255, 255, 255, 0.03)',
                      transition: 'all 0.1s ease',
                      height: 64,
                      display: 'flex',
                      alignItems: 'center',
                      zIndex: 2,
                      position: 'relative',
                      borderBottomLeftRadius: isExpanded ? 0 : 'sm',
                      borderBottomRightRadius: isExpanded ? 0 : 'sm',
                    }}
                    onMouseEnter={(e) => {
                      if (player.isMe) {
                        e.currentTarget.style.backgroundColor = 'rgba(56, 72, 90, 0.75)';
                      } else {
                        e.currentTarget.style.backgroundColor = 'rgba(255, 255, 255, 0.12)';
                      }
                    }}
                    onMouseLeave={(e) => {
                      if (player.isMe) {
                        e.currentTarget.style.backgroundColor = 'rgba(56, 72, 90, 0.6)';
                      } else {
                        e.currentTarget.style.backgroundColor = 'rgba(255, 255, 255, 0.05)';
                      }
                    }}
                    onClick={() => handleToggleExpand(player.steamId)}
                  >
                    <Group px="md" gap="sm" style={{ width: '100%' }}>
                      <Box
                        onClick={(e) => { e.stopPropagation(); handleOpenProfile(player.steamId); }}
                        style={{
                          height: 50,
                          width: 50,
                          borderRadius: 6,
                          backgroundImage: `url('${player.avatarUrl}')`,
                          backgroundSize: 'cover',
                          backgroundPosition: 'center',
                          backgroundColor: '#151515',
                          flexShrink: 0,
                          border: '1px solid rgba(255,255,255,0.05)',
                          cursor: 'pointer'
                        }}
                      />
                      <Box style={{ flex: 1, minWidth: 0 }}>
                        <Text fw={500} c={player.rank === 'superadmin' ? 'red.5' : player.rank === 'admin' ? 'blue.5' : 'white'} style={{ fontSize: '18px' }} truncate>
                          {player.name}
                        </Text>
                        <Text size="xs" c={player.rank === 'superadmin' ? 'red.8' : 'dimmed'} style={{ textTransform: 'uppercase', fontSize: '12px', fontWeight: 500, lineHeight: 1, letterSpacing: 0.5 }}>
                          {player.rank}
                        </Text>
                      </Box>

                      <Box style={{ display: 'flex', gap: 0, alignItems: 'center' }}>
                        <Text fw={500} c="#07de20" w={80} ta="center" style={{ fontSize: '18px' }}>10k$</Text>
                        <Text fw={500} c="white" w={140} ta="center" style={{ fontSize: '18px' }}>Unemployed</Text>
                        <Text fw={500} c="white" w={80} ta="center" style={{ fontSize: '18px' }}>{player.playtime}</Text>
                        <Text fw={500} c="white" w={70} ta="center" style={{ fontSize: '18px' }}>{player.kills}</Text>
                        <Text fw={500} c="white" w={70} ta="center" style={{ fontSize: '18px' }}>{player.deaths}</Text>
                        <Text fw={500} c="white" w={70} ta="center" style={{ fontSize: '18px' }}>
                          {player.ping}
                        </Text>
                      </Box>
                    </Group>
                  </Paper>

                  {/* Ratings Panel (Expandable) */}
                  <Collapse in={isExpanded} transitionDuration={250} transitionTimingFunction="cubic-bezier(0.4, 0, 0.2, 1)">
                    <Paper
                      p="md"
                      bg="rgba(35, 40, 45, 0.6)"
                      style={{ 
                        border: '1px solid rgba(255, 255, 255, 0.08)',
                        borderTop: 'none',
                        borderTopLeftRadius: 0,
                        borderTopRightRadius: 0,
                        borderBottomLeftRadius: 12,
                        borderBottomRightRadius: 12,
                        marginTop: 0,
                        position: 'relative',
                        zIndex: 1,
                        overflow: 'hidden' // Ensure content doesn't bleed during animation
                      }}
                    >
                      <Group justify="space-between" align="start">
                        {/* Left Side: Buttons */}
                        <Box style={{ flexShrink: 0 }}>
                          {isAdmin && !player.isMe && (
                            <Stack gap="xs" w={180}>
                              <Text size="xs" fw={900} c="#07de20" ta="left" style={{ letterSpacing: 1 }}>ADMIN TOOLS</Text>
                              <Group gap="xs">
                                <Button size="compact-xs" color="red" variant="filled" onClick={(e) => { e.stopPropagation(); handleAdminAction(player.steamId, 'kick'); }}>KICK</Button>
                                <Button size="compact-xs" color="orange" variant="outline" onClick={(e) => { e.stopPropagation(); handleAdminAction(player.steamId, 'mute'); }}>MUTE</Button>
                              </Group>
                              <Group gap="xs">
                                <Button size="compact-xs" color="red" variant="outline" onClick={(e) => { e.stopPropagation(); handleAdminAction(player.steamId, 'ban_1h'); }}>1H BAN</Button>
                                <Button size="compact-xs" color="red" variant="outline" onClick={(e) => { e.stopPropagation(); handleAdminAction(player.steamId, 'ban_perm'); }}>PERMBAN</Button>
                              </Group>
                            </Stack>
                          )}
                        </Box>

                        {/* Ratings (Right) */}
                        <SimpleGrid cols={5} spacing="xs" style={{ maxWidth: '400px' }}>
                          {Object.entries(RATING_EMOJIS).map(([key, { emoji, color, label }]) => {
                            const { count, isRatedByMe } = getRatingInfo(key as keyof PlayerRatings);
                            
                            return (
                              <Tooltip label={label} position="top" withArrow key={key} transitionProps={{ transition: 'fade', duration: 150 }}>
                                <ActionIcon
                                  variant="subtle"
                                  color={color}
                                  size="xl"
                                  style={{
                                    flexDirection: 'column',
                                    height: 'auto',
                                    padding: '8px',
                                    background: isRatedByMe ? 'rgba(7, 222, 32, 0.2)' : 'rgba(255, 255, 255, 0.02)',
                                    border: isRatedByMe ? '1px solid rgba(7, 222, 32, 0.4)' : '1px solid rgba(255, 255, 255, 0.05)',
                                    gap: 2,
                                    transition: 'all 0.15s ease'
                                  }}
                                  onClick={(e) => {
                                    e.stopPropagation();
                                    handleRatingClick(player.steamId, key as keyof PlayerRatings);
                                  }}
                                >
                                  <Text size="xl" style={{ lineHeight: 1 }}>{emoji}</Text>
                                  <Text size="xs" fw={900} c="white">
                                    {count}
                                  </Text>
                                </ActionIcon>
                              </Tooltip>
                            );
                          })}
                        </SimpleGrid>
                      </Group>
                    </Paper>
                  </Collapse>
                </Box>
              );
            })}
          </Stack>
        </ScrollArea>

        {/* Footer */}
        <Box p="xs" style={{ background: 'rgba(0, 0, 0, 0.4)', borderTop: '1px solid rgba(255, 255, 255, 0.1)' }}>
          <Text size="xs" ta="center" c="dimmed" fw={900} style={{ letterSpacing: 1.5 }}>
            RIGHT CLICK TO UNLOCK MOUSE • CLICK PLAYER TO RATE
          </Text>
        </Box>
      </Paper>
    </Box>
  );
}

function normalizeUser(payload?: MenuUserPayload): MenuUser {
  return {
    name: payload?.name || fallbackUser.name,
    steamId: payload?.steamId || payload?.steamid || fallbackUser.steamId,
    rank: payload?.rank || fallbackUser.rank,
    avatarUrl: payload?.avatarUrl || fallbackUser.avatarUrl,
  };
}

function normalizeLeaderboard(payload?: LeaderboardEntryPayload[]): LeaderboardEntry[] {
  if (!payload?.length) return [];

  return payload.map((entry) => ({
    name: entry.name || 'Unknown Player',
    steamId: entry.steamId || entry.steamid || '0',
    rank: entry.rank || 'player',
    hours: entry.hours || '0h',
    avatarUrl: entry.avatarUrl || '',
  }));
}

function getAvatarBackgroundImage(avatarUrl: string) {
  return avatarUrl ? `url('${avatarUrl}')` : 'none';
}

function getEmojiImageUrl(emoji: string) {
  const codePoints = Array.from(emoji)
    .map((char) => char.codePointAt(0)?.toString(16))
    .filter(Boolean);
  return `https://cdnjs.cloudflare.com/ajax/libs/twemoji/14.0.2/72x72/${codePoints.join('-')}.png`;
}

export default function App() {
  const [activeTab, setActiveTab] = useState<NavigationTab>('jobs');
  const [language, setLanguage] = useState<Language>(readInitialLanguage);
  const payload = readInitialPayload();

  // Check mode from URL
  const mode = new URLSearchParams(window.location.search).get('mode');

  if (mode === 'scoreboard') {
    return <Scoreboard data={payload} />;
  }

  if (mode === 'soundcloud') {
    return <SoundCloudPlayer />;
  }

  if (mode === 'proxy-test') {
    return <ProxyTest />;
  }

  const userData = normalizeUser(payload.user);
  const leaderboardData = normalizeLeaderboard(payload.leaderboard);
  const t = translations[language];
  const localizedJobs = jobTranslations[language];

  function updateLanguage(nextLanguage: Language) {
    setLanguage(nextLanguage);
    window.localStorage.setItem('f4menu-language', nextLanguage);
  }

  function getRankLabel(rank: string) {
    const normalizedRank = rank.toLowerCase() as Rank;
    return t.ranks[normalizedRank] || rank;
  }

  const renderContent = () => {
    switch (activeTab) {
      case 'jobs':
        return (
          <Box p="md">
            <Title order={2} mb="xl" c="white">{t.jobsTitle}</Title>
            <SimpleGrid cols={3} spacing="lg">
              {jobs.map((job) => (
                <Paper 
                  key={job.id} 
                  p="md" 
                  radius="md" 
                  withBorder 
                  bg="#1c1c1c" 
                  style={{ 
                    borderColor: '#333',
                    height: 220,
                    display: 'flex',
                    flexDirection: 'column',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    textAlign: 'center',
                    cursor: 'pointer',
                    transition: 'transform 0.1s',
                  }}
                  onMouseEnter={(e) => e.currentTarget.style.transform = 'scale(1.02)'}
                  onMouseLeave={(e) => e.currentTarget.style.transform = 'scale(1)'}
                >
                  <Box>
                    <Title order={4} mb="xs" c="white">{localizedJobs[job.id].name}</Title>
                    <Badge color="green" variant="light" mb="sm">{job.salary} {t.statusPerMinute}</Badge>
                    <Text size="xs" c="dimmed" lineClamp={2}>{localizedJobs[job.id].desc}</Text>
                  </Box>
                  <Button fullWidth mt="md" size="compact-xs" variant="light" color="#07de20" style={{ color: '#07de20', borderColor: '#07de20' }}>{t.selectJob}</Button>
                </Paper>
              ))}
            </SimpleGrid>
          </Box>
        );

      case 'leaderboards':
        return (
          <Box p="md">
            <Title order={2} mb="xl" c="white">{t.leaderboardsTitle}</Title>
            <Paper p="md" radius="md" withBorder bg="#1c1c1c" style={{ borderColor: '#333' }}>
              <Group mb="md">
                <IconClock size={24} color="#07de20" />
                <Title order={3} c="white">{t.topPlaytime}</Title>
              </Group>
              <Table verticalSpacing="sm" style={{ color: '#eee' }}>
                <Table.Thead>
                  <Table.Tr style={{ borderColor: '#333' }}>
                    <Table.Th style={{ color: '#aaa' }}>{t.table.player}</Table.Th>
                    <Table.Th style={{ color: '#aaa' }}>{t.table.time}</Table.Th>
                    <Table.Th style={{ color: '#aaa' }}>{t.table.rank}</Table.Th>
                  </Table.Tr>
                </Table.Thead>
                <Table.Tbody>
                  {leaderboardData.map((lb) => (
                    <Table.Tr key={lb.steamId} style={{ borderColor: '#222' }}>
                      <Table.Td>
                        <Group gap="sm">
                          <Box 
                            style={{ 
                              width: 32, 
                              height: 32, 
                              borderRadius: 4, 
                              backgroundImage: getAvatarBackgroundImage(lb.avatarUrl),
                              backgroundSize: 'cover',
                              backgroundPosition: 'center',
                              backgroundColor: '#222',
                              border: '1px solid #333'
                            }} 
                          />
                          <Text size="sm" fw={500}>{lb.name}</Text>
                        </Group>
                      </Table.Td>
                      <Table.Td>{lb.hours}</Table.Td>
                      <Table.Td>
                        <Badge 
                          color={lb.rank === 'superadmin' ? 'red' : lb.rank === 'admin' ? 'blue' : 'gray'} 
                          variant="filled"
                        >
                          {getRankLabel(lb.rank)}
                        </Badge>
                      </Table.Td>
                    </Table.Tr>
                  ))}
                </Table.Tbody>
              </Table>
            </Paper>
          </Box>
        );

      case 'settings':
        return (
          <Box p="md">
            <Title order={2} mb="xl" c="white">{t.settingsTitle}</Title>
            <Stack gap="lg">
              <Paper p="xl" radius="md" withBorder bg="#1c1c1c" style={{ borderColor: '#333' }}>
                <Stack gap="md">
                  <Box>
                    <Title order={3} c="white">{t.languageTitle}</Title>
                  </Box>
                  <Group gap="md">
                    {languageOptions.map((option) => (
                      <Button
                        key={option.id}
                        variant={language === option.id ? 'filled' : 'light'}
                        color={language === option.id ? 'green' : 'gray'}
                        onClick={() => updateLanguage(option.id)}
                        style={{
                          minWidth: 110,
                          backgroundColor: language === option.id ? '#07de20' : '#25262b',
                          color: language === option.id ? '#000' : '#fff',
                          border: language === option.id ? '1px solid #07de20' : '1px solid #333',
                        }}
                      >
                        <Box
                          component="img"
                          src={getEmojiImageUrl(option.emoji)}
                          alt={option.emoji}
                          style={{
                            width: 24,
                            height: 16,
                            borderRadius: 3,
                            border: '1px solid rgba(255,255,255,0.2)',
                            display: 'inline-block',
                            marginRight: 8,
                            verticalAlign: 'middle',
                            objectFit: 'cover',
                            boxShadow: '0 0 0 1px rgba(0,0,0,0.25) inset',
                          }}
                        />
                        {option.label}
                      </Button>
                    ))}
                  </Group>
                </Stack>
              </Paper>
            </Stack>
          </Box>
        );

      case 'donate':
        return (
          <Box p="md" maw={500} mx="auto">
            <Title order={2} mb="xl" style={{ textAlign: 'center' }} c="white">{t.premiumTitle}</Title>
            <Paper p="xl" radius="md" withBorder bg="#1c1c1c" style={{ textAlign: 'center', borderColor: '#333' }}>
              <Box mb="md"><IconCreditCard size={64} color="#07de20" /></Box>
              <Title order={3} mb="xs" c="white">{t.premiumPlan}</Title>
              <Text size="sm" c="dimmed" mb="xl">
                {t.premiumDescription}
              </Text>
              <Title order={1} mb="xl" c="#07de20">
                $10.00 <Text span size="sm" c="dimmed" fw={400}>/ month</Text>
              </Title>
              <Button fullWidth size="lg" color="gray" disabled variant="light" leftSection={<IconX size={18} />}>
                {t.premiumUnavailable}
              </Button>
            </Paper>
          </Box>
        );

      case 'socials':
        return (
          <Box p="md">
            <Title order={2} mb="xl" c="white">{t.socialsTitle}</Title>
            <SimpleGrid cols={{ base: 1, sm: 2 }} spacing="lg">
              <Paper 
                p="xl" 
                radius="md" 
                withBorder 
                bg="#1c1c1c" 
                style={{ 
                  borderColor: '#333', 
                  aspectRatio: '1/1', 
                  display: 'flex', 
                  flexDirection: 'column', 
                  alignItems: 'center', 
                  justifyContent: 'center',
                  textAlign: 'center'
                }}
              >
                <IconBrandDiscord size={64} color="#5865F2" />
                <Title order={4} mt="md" c="white">{t.discordTitle}</Title>
                <Text size="xs" c="dimmed" mb="md">{t.discordDescription}</Text>
                <Button color="indigo" variant="light" size="compact-sm">{t.discordButton}</Button>
              </Paper>
              <Paper 
                p="xl" 
                radius="md" 
                withBorder 
                bg="#1c1c1c" 
                style={{ 
                  borderColor: '#333', 
                  aspectRatio: '1/1', 
                  display: 'flex', 
                  flexDirection: 'column', 
                  alignItems: 'center', 
                  justifyContent: 'center',
                  textAlign: 'center'
                }}
              >
                <IconBrandTelegram size={64} color="#229ED9" />
                <Title order={4} mt="md" c="white">{t.telegramTitle}</Title>
                <Text size="xs" c="dimmed" mb="md">{t.telegramDescription}</Text>
                <Button color="blue" variant="light" size="compact-sm">{t.telegramButton}</Button>
              </Paper>
            </SimpleGrid>
          </Box>
        );

      default:
        return null;
    }
  };

  return (
    <Box
      style={{
        width: '100vw',
        height: '100vh',
        background: 'rgba(0,0,0,0.5)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
      }}
    >
      <Box
        style={{
          width: '900px',
          height: '650px',
          backgroundColor: 'rgba(10, 20, 30, 0.85)',
          borderRadius: 16,
          border: '1px solid rgba(255, 255, 255, 0.1)',
          display: 'flex',
          overflow: 'hidden',
          position: 'relative',
          boxShadow: '0 25px 60px rgba(0,0,0,0.8)',
        }}
      >
        <ActionIcon
          onClick={handleClose}
          variant="subtle"
          color="gray"
          size="lg"
          style={{
            position: 'absolute',
            top: 10,
            right: 10,
            zIndex: 1000,
          }}
        >
          <IconX size={18} />
        </ActionIcon>

        {/* Sidebar */}
        <Box
          style={{
            width: 240,
            flexShrink: 0,
            backgroundColor: 'rgba(0, 0, 0, 0.4)',
            borderRight: '1px solid rgba(255, 255, 255, 0.1)',
            display: 'flex',
            flexDirection: 'column',
            padding: 20,
            overflowY: 'auto',
          }}
        >
          <Box mb="xl">
            <Title order={3} style={{ color: '#07de20', fontWeight: 700 }}>X PROJECT</Title>
            <Text size="xs" c="dimmed" style={{ letterSpacing: 1 }}>{t.menuLabel}</Text>
          </Box>

          <Stack gap={4}>
            {navLinks.map((link) => (
              <Box
                key={link.id}
                onClick={() => setActiveTab(link.id)}
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  gap: 12,
                  padding: '12px 16px',
                  borderRadius: 4,
                  cursor: 'pointer',
                  backgroundColor: activeTab === link.id ? 'rgba(7, 222, 32, 0.1)' : 'transparent',
                  color: activeTab === link.id ? '#07de20' : '#aaa',
                  borderLeft: activeTab === link.id ? '3px solid #07de20' : '3px solid transparent',
                  transition: 'all 0.15s ease',
                }}
              >
                <link.icon size={20} />
                <Text size="sm" fw={activeTab === link.id ? 700 : 500}>{t.nav[link.id]}</Text>
              </Box>
            ))}
          </Stack>

          <Box style={{ marginTop: 'auto', paddingTop: 20, borderTop: '1px solid rgba(255, 255, 255, 0.1)' }}>
            <Group gap="sm">
              <Box
                style={{
                  width: 40,
                  height: 40,
                  borderRadius: 6,
                  backgroundImage: getAvatarBackgroundImage(userData.avatarUrl),
                  backgroundSize: 'cover',
                  backgroundPosition: 'center',
                  backgroundColor: '#222',
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  flexShrink: 0,
                  border: '1px solid rgba(255, 255, 255, 0.1)'
                }}
              />
              <Box>
                <Text size="sm" fw={700} c="white">{userData.name}</Text>
                <Text size="xs" c="dimmed" style={{ textTransform: 'uppercase', fontWeight: 600 }}>{getRankLabel(userData.rank)}</Text>
              </Box>
            </Group>
          </Box>
        </Box>

        {/* Main content */}
        <ScrollArea style={{ flex: 1, backgroundColor: 'transparent' }} type="scroll">
          {renderContent()}
        </ScrollArea>
      </Box>
    </Box>
  );
}

