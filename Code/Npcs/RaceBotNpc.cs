using System;
using System.Collections.Generic;
using System.Linq;
using VeloxNeo.Driving;

namespace Sandbox.Npcs;

[Title( "Race Bot NPC" )]
[Category( "NPCs" )]
[Icon( "smart_toy" )]
public sealed class RaceBotNpc : Component
{
	private const string TerryModelPath = "models/citizen/citizen.vmdl";
	private static readonly Vector3 SeatedLocalOffset = new( 9f, 0f, 4f );

	private static readonly string[] BotNames =
	[
		"Racer", "Speedy", "Drift", "Turbo", "Nitro",
		"Flash", "Bolt", "Viper", "Shadow", "Ghost",
		"Storm", "Blaze", "Thunder", "Falcon", "Hawk"
	];

	private static readonly Clothing.ClothingCategory[] TopCategories =
	[
		Clothing.ClothingCategory.Shirt,
		Clothing.ClothingCategory.TShirt,
		Clothing.ClothingCategory.Hoodie,
		Clothing.ClothingCategory.Sweatshirt,
	];

	private static readonly Clothing.ClothingCategory[] BottomCategories =
	[
		Clothing.ClothingCategory.Trousers,
		Clothing.ClothingCategory.Jeans,
		Clothing.ClothingCategory.Shorts,
	];

	private static readonly Clothing.ClothingCategory[] FootwearCategories =
	[
		Clothing.ClothingCategory.Boots,
		Clothing.ClothingCategory.Shoes,
		Clothing.ClothingCategory.Trainers,
	];

	private static readonly Clothing.ClothingCategory[] HatCategories =
	[
		Clothing.ClothingCategory.Hat,
		Clothing.ClothingCategory.HatBeanie,
		Clothing.ClothingCategory.HatCap,
		Clothing.ClothingCategory.HatFormal,
		Clothing.ClothingCategory.Headwear,
	];

	private static readonly Clothing.ClothingCategory[] GlassesCategories =
	[
		Clothing.ClothingCategory.GlassesEye,
		Clothing.ClothingCategory.GlassesSun,
		Clothing.ClothingCategory.GlassesSpecial,
		Clothing.ClothingCategory.Eyewear,
	];

	private static readonly BaseChair.AnimatorSitPose[] SeatPoses =
	[
		BaseChair.AnimatorSitPose.Chair,
		BaseChair.AnimatorSitPose.ChairCrossed,
		BaseChair.AnimatorSitPose.ChairForward
	];

	[Sync( SyncFlags.FromHost )] public string BotName { get; private set; } = "Bot";

	private SkinnedModelRenderer _renderer;
	private Dresser _dresser;
	private float _seatedAnimationHeight;
	private BaseChair.AnimatorSitPose _seatedPose = BaseChair.AnimatorSitPose.ChairForward;

	public void Configure( string name = null )
	{
		if ( !Networking.IsHost )
			return;

		BotName = name ?? BotNames[Random.Shared.Int( 0, BotNames.Length - 1 )];
	}

	private VeloxNeoVehicle.Seat _occupiedSeat;

	public void SitInVehicle( VeloxNeoVehicle vehicle, VeloxNeoVehicle.Seat seat )
	{
		if ( !Networking.IsHost || !vehicle.IsValid() || !seat.IsValid() )
			return;

		_occupiedSeat = seat;
		seat.BotOccupant = this;

		// Random sit pose like taxi passengers
		_seatedPose = SeatPoses[Random.Shared.Int( 0, SeatPoses.Length - 1 )];

		var seatPoint = seat.SeatPosition ?? seat.GameObject;
		GameObject.Parent = seatPoint;
		LocalPosition = SeatedLocalOffset;
		LocalRotation = Rotation.Identity;
		_seatedAnimationHeight = seat.SitHeight * 12f;

		ApplySeatedAnimation( _seatedPose );
	}

	protected override void OnDestroy()
	{
		if ( _occupiedSeat.IsValid() && _occupiedSeat.BotOccupant == this )
			_occupiedSeat.BotOccupant = null;

		base.OnDestroy();
	}

	protected override void OnStart()
	{
		EnsureTerryVisual();
		base.OnStart();
	}

	protected override void OnUpdate()
	{
		if ( GameObject.Parent.IsValid() )
		{
			ApplySeatedAnimation( _seatedPose );
		}
	}

	private void EnsureTerryVisual()
	{
		_renderer = Components.Get<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		if ( _renderer.IsValid() )
			return;

		var visual = new GameObject( true, "terry_visual" );
		visual.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		visual.Parent = GameObject;
		visual.LocalPosition = Vector3.Zero;
		visual.LocalRotation = Rotation.Identity;
		visual.LocalScale = 1f;

		_renderer = visual.Components.Create<SkinnedModelRenderer>();
		_renderer.Model = Model.Load( TerryModelPath );
		_renderer.UseAnimGraph = true;

		_dresser = visual.Components.Create<Dresser>();
		_dresser.BodyTarget = _renderer;
		ApplyRandomOutfit();
	}

	private void ApplyRandomOutfit()
	{
		if ( !_dresser.IsValid() || !_renderer.IsValid() )
			return;

		var all = ResourceLibrary.GetAll<Clothing>()
			.Where( c => !c.ResourcePath.Contains( "labcoat" ) )
			.ToList();

		var outfit = new ClothingContainer
		{
			Height = Random.Shared.Float( 0.35f, 0.65f ),
			Age = Random.Shared.Float( 0.15f, 0.65f ),
			Tint = Random.Shared.Float( 0.05f, 0.85f )
		};

		var top = PickRandomClothing( all, TopCategories );
		var bottom = PickRandomClothing( all, BottomCategories );
		var shoe = PickRandomClothing( all, FootwearCategories );
		var hat = Random.Shared.Float( 0f, 1f ) > 0.2f ? PickRandomClothing( all, HatCategories ) : null;
		var glasses = Random.Shared.Float( 0f, 1f ) > 0.5f ? PickRandomClothing( all, GlassesCategories ) : null;

		if ( top is not null ) outfit.Add( top );
		if ( bottom is not null ) outfit.Add( bottom );
		if ( shoe is not null ) outfit.Add( shoe );
		if ( hat is not null ) outfit.Add( hat );
		if ( glasses is not null ) outfit.Add( glasses );

		_dresser.Clear();
		outfit.Apply( _renderer );
	}

	private static Clothing PickRandomClothing( List<Clothing> all, Clothing.ClothingCategory[] categories )
	{
		var candidates = all.Where( c => categories.Contains( c.Category ) ).ToList();
		if ( !candidates.Any() )
			return null;

		return candidates[Random.Shared.Int( 0, candidates.Count - 1 )];
	}

	private void ApplySeatedAnimation( BaseChair.AnimatorSitPose pose )
	{
		if ( !_renderer.IsValid() )
			return;

		_renderer.Set( "sit", (int)pose );
		_renderer.Set( "sit_offset_height", _seatedAnimationHeight );
		_renderer.Set( "b_grounded", true );
		_renderer.Set( "move_speed", 0f );
		_renderer.Set( "move_groundspeed", 0f );
		_renderer.Set( "move_x", 0f );
		_renderer.Set( "move_y", 0f );
		_renderer.Set( "move_z", 0f );
	}
}
