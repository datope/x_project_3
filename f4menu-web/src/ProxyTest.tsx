import { useState, useRef } from 'react';
import { Box, TextInput, Button, Title, Paper, Text, Stack, Group } from '@mantine/core';

export default function ProxyTest() {
  const [url, setUrl] = useState('');
  const [streamUrl, setStreamUrl] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const audioRef = useRef<HTMLAudioElement>(null);

  const handleFetch = async () => {
    if (!url) return;
    setLoading(true);
    setError(null);
    setStreamUrl('');

    try {
      // 1. Fetch stream info from our backend
      const res = await fetch(`/api/sc-stream?url=${encodeURIComponent(url)}`);
      if (!res.ok) {
        const text = await res.text();
        throw new Error(text || 'Failed to fetch stream info');
      }

      const data = await res.json();
      if (data.error) {
        throw new Error(data.error);
      }

      // 2. Set the streamUrl (this should be our /api/sc-proxy URL now)
      setStreamUrl(data.streamUrl);

      // 3. Play the audio
      if (audioRef.current) {
        audioRef.current.src = data.streamUrl;
        audioRef.current.play();
      }
    } catch (err: any) {
      setError(err.message || String(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <Box
      style={{
        width: '100vw',
        height: '100vh',
        background: '#111',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
      }}
    >
      <Paper p="xl" radius="md" style={{ width: 600, background: '#222', border: '1px solid #333' }}>
        <Stack gap="lg">
          <Title order={3} c="white">SoundCloud Proxy Test</Title>
          <Text size="sm" c="dimmed">
            Enter a SoundCloud track URL to test if the new proxy backend handles it correctly.
          </Text>

          <Group align="flex-end">
            <TextInput
              label="SoundCloud URL"
              placeholder="https://soundcloud.com/user/track"
              value={url}
              onChange={(e) => setUrl(e.currentTarget.value)}
              style={{ flex: 1 }}
              styles={{
                input: { background: '#111', color: 'white', border: '1px solid #444' },
                label: { color: '#ccc' },
              }}
            />
            <Button onClick={handleFetch} loading={loading} color="green">
              Test Play
            </Button>
          </Group>

          {error && (
            <Text c="red" size="sm">
              Error: {error}
            </Text>
          )}

          {streamUrl && (
            <Box>
              <Text size="xs" c="dimmed" mb="xs" style={{ wordBreak: 'break-all' }}>
                Streaming from: {streamUrl}
              </Text>
              <audio ref={audioRef} controls style={{ width: '100%' }} />
            </Box>
          )}
        </Stack>
      </Paper>
    </Box>
  );
}
