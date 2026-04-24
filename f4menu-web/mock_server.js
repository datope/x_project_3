const express = require('express');
const fs = require('fs');

const app = express();

app.get('/api/sc-proxy/stream.mp3', (req, res) => {
    // If range is present, just return 200 ok
    res.setHeader('Content-Type', 'audio/mpeg');
    res.setHeader('Transfer-Encoding', 'chunked');
    
    // Pipe the local mp3 file slowly
    const readStream = fs.createReadStream('test_stream.mp3');
    readStream.pipe(res);
});

app.listen(3001, () => console.log('Mock server on 3001'));
