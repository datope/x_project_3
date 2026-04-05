namespace Sandbox.Driving;

public sealed partial class Car
{
	[Property, Group( "Customs" ), Sync, Change( nameof( OnStickersChanged ) )]
	public NetList<Sticker> Stickers { get; set; } = [];
	private List<Sticker> _sortedStickers = [];

	internal void InitStickers()
	{
		SubscribeToStickers();
		SortStickers();
		ApplyStickers();
	}

	private void SubscribeToStickers()
	{
		Stickers.OnChanged -= OnStickerListChanged;
		Stickers.OnChanged += OnStickerListChanged;
	}

	private void OnStickerListChanged( NetListChangeEvent<Sticker> _ )
	{
		SortStickers();
		ApplyStickers();
	}

	private void OnStickersChanged( NetList<Sticker> _, NetList<Sticker> __ )
	{
		SortStickers();
		ApplyStickers();
	}

	private void SortStickers()
	{
		_sortedStickers.Clear();
		for ( int i = 0; i < Stickers.Count; i++ )
			_sortedStickers.Add( Stickers[i] );
		_sortedStickers.Sort( ( a, b ) => a.Layer.CompareTo( b.Layer ) );
	}


	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void BroadcastStickers()
	{
		SubscribeToStickers();
		ApplyStickers();
	}

	internal List<Sticker> StickerOverride { get; set; }

	internal async Task ForceBakeStickers()
	{
		SortStickers();
		await StickerBaker.BakeAndApply( this, StickerOverride ?? _sortedStickers );
	}

	private void ApplyStickers()
	{
		if ( Application.IsHeadless )
			return;
		StickerBaker.MarkDirty( this );
	}
}
