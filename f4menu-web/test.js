import play from 'play-dl';

async function run() {
  const clientID = await play.getFreeClientID();
  await play.setToken({ soundcloud: { client_id: clientID } });
  
  const scUrl = 'https://soundcloud.com/postmalone/circles';
  let info;
  try {
      info = await play.soundcloud(scUrl);
  } catch(e) {
      console.error('Initial fetch failed:', e);
      return;
  }
  
  if (info.type === 'track') {
      console.log('trackInfo.url:', info.url);
      console.log('trackInfo.permalink:', info.permalink);

      try {
          const streamInfo = await play.stream_from_info(info);
          console.log('stream_from_info URL:', streamInfo.url);
      } catch (e) {
        console.error('track fetch or stream_from_info Error:', e);
      }
  }
}

run().catch(console.error);
