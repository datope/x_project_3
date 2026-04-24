import fetch from 'node-fetch';
import play from 'play-dl';
import express from 'express';

const app = express();

app.get('/test', async (req, res) => {
    const scUrl = 'https://soundcloud.com/postmalone/circles';
    const startTime = 10;
    try {
        const clientID = await play.getFreeClientID();
        await play.setToken({ soundcloud: { client_id: clientID } });
        
        const info = await play.soundcloud(scUrl);
        const streamInfo = await play.stream_from_info(info);
        
        const m3u8Url = streamInfo.url;
        const m3u8Res = await fetch(m3u8Url);
        if (!m3u8Res.ok) throw new Error('m3u8 fetch failed');
        
        const m3u8Text = await m3u8Res.text();
        const lines = m3u8Text.split('\n');
        
        const segments = [];
        let currentTotalTime = 0;
        
        for (let i = 0; i < lines.length; i++) {
            const line = lines[i].trim();
            if (line.startsWith('#EXTINF:')) {
                const duration = parseFloat(line.substring(8).split(',')[0]);
                const segUrl = lines[i + 1].trim();
                
                if (currentTotalTime + duration > startTime) {
                    segments.push(segUrl);
                }
                currentTotalTime += duration;
                i++; // skip next line as it's the url
            }
        }
        
        res.writeHead(200, {
            'Content-Type': 'audio/mpeg',
            'Cache-Control': 'no-cache, no-store, must-revalidate',
            'Pragma': 'no-cache',
            'Expires': '0',
            'Connection': 'close'
        });

        // sequentially fetch and pipe
        for (const segUrl of segments) {
            try {
                const segRes = await fetch(segUrl);
                if (segRes.ok) {
                    const arrayBuffer = await segRes.arrayBuffer();
                    res.write(Buffer.from(arrayBuffer));
                }
            } catch(e) {
                console.error('segment fetch error', e);
            }
        }
        res.end();
        console.log('done');
    } catch(e) {
        console.error(e);
        res.status(500).send('error');
    }
});

app.listen(3002, () => console.log('test server on 3002'));
