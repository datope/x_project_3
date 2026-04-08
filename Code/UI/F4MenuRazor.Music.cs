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
			var raw = GetLocalPlayerMusicPlaylistUrl();
			return string.IsNullOrWhiteSpace( raw ) ? SoundCloudPlaylistHelper.DefaultPlaylistUrl : raw;
		}
	}

	public void SaveMusicPlaylist()
	{
		var playerData = PlayerData.For( Connection.Local );
		if ( playerData is null || !playerData.IsValid() )
			return;

		var normalized = SoundCloudPlaylistHelper.NormalizePlaylistInput( _musicPlaylistInput );
		if ( string.IsNullOrWhiteSpace( normalized ) )
			normalized = SoundCloudPlaylistHelper.DefaultPlaylistUrl;

		_musicPlaylistInput = normalized;

		if ( Networking.IsHost )
			playerData.SoundCloudPlaylistUrl = normalized;
		else
			playerData.RpcSetSoundCloudPlaylistUrl( normalized );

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
		var playerData = PlayerData.For( Connection.Local );
		return playerData?.IsValid() == true ? playerData.SoundCloudPlaylistUrl ?? "" : "";
	}
}
