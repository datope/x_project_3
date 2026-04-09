import play from 'play-dl';

async function test() {
  try {
    const clientID = await play.getFreeClientID();
    await play.setToken({ soundcloud: { client_id: clientID } });
    
    const info = await play.soundcloud('https://soundcloud.com/slicemane/sets/night-drive-phonk-2');
    console.log(info.type);
    if (info.type === 'playlist') {
        const tracks = await info.all_tracks();
        console.log(tracks[0].url);
        const streamInfo = await play.stream_from_info(await play.soundcloud(tracks[0].url));
        console.log(streamInfo.url);
    } else {
        const streamInfo = await play.stream_from_info(info);
        console.log(streamInfo.url);
    }
  } catch (e) {
    console.error(e);
  }
}
test();