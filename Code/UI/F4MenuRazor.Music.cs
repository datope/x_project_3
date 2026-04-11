namespace Sandbox.UI;

public sealed partial class F4MenuRazor
{
	private string _musicPlaylistInput;

	public string MusicPlaylistInput
	{
		get => _musicPlaylistInput ?? DisplayedMusicPlaylistUrl;
		set => _musicPlaylistInput = value;
	}

	public string DisplayedMusicPlaylistUrl
	{
		get
		{
			return SoundCloudPlaylistHelper.GetLocalPlayerPlaylistOrDefault();
		}
	}

	public void SaveMusicPlaylist()
	{
		var saved = SoundCloudPlaylistHelper.SavePlaylistForLocalPlayer( _musicPlaylistInput );
		if ( saved != null )
			_musicPlaylistInput = saved;
		// if saved is null the URL was invalid — keep the draft as-is so the user can fix it

		StateHasChanged();
	}

	public void ResetMusicPlaylist()
	{
		_musicPlaylistInput = SoundCloudPlaylistHelper.DefaultPlaylistUrl;
		SaveMusicPlaylist();
	}

	private void SyncMusicPlaylistDraftFromPlayer()
	{
		// Сбрасываем черновик в null — getter покажет актуальное значение из PlayerData.
		// Намеренно не читаем PlayerData здесь: данные могут ещё не загрузиться из БД,
		// и установка черновика сейчас перезапишет уже загруженный URL после подгрузки.
		_musicPlaylistInput = null;
	}

	private static string GetLocalPlayerMusicPlaylistUrl()
	{
		return SoundCloudPlaylistHelper.GetLocalPlayerPlaylistOrDefault();
	}
}
