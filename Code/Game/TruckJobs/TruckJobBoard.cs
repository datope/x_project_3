using Sandbox;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// <summary>
/// Сетевой синглтон. Хост держит общий пул из <see cref="MissionSlotCount"/> заказов; клиенты читают через
/// <see cref="MissionsJson"/>. Логика «кто первый забрал» — на хосте: <see cref="ClaimMissionRpc"/>.
/// </summary>
[Title( "Truck Job Board" )]
[Category( "Gameplay" )]
public sealed class TruckJobBoard : Component
{
	public const int MissionSlotCount = 5;

	/// <summary> Минимальное/максимальное «время жизни» заказа на доске (секунды). </summary>
	private const float MissionMinLifetimeSeconds = 90f;
	private const float MissionMaxLifetimeSeconds = 240f;

	private const float MinDistanceKm = 1.5f;
	private const float MaxDistanceKm = 14f;

	/// <summary> Бонус за километр сверху к цене за проп. </summary>
	private const long DollarsPerKm = 22L;

	/// <summary> Текущая доска как JSON; меняется только хостом, синкается всем. </summary>
	[Sync( SyncFlags.FromHost )] public string MissionsJson { get; set; } = "[]";

	/// <summary> Серверная ревизия (для клиентских хешей UI). </summary>
	[Sync( SyncFlags.FromHost )] public int Revision { get; set; }

	private readonly List<TruckJobMission> _hostMissions = new();

	public static TruckJobBoard Instance
	{
		get
		{
			foreach ( var scene in Sandbox.Scene.All )
			{
				if ( scene is null || !scene.IsValid )
					continue;
				var found = scene.GetAllComponents<TruckJobBoard>().FirstOrDefault( x => x.IsValid() );
				if ( found is not null )
					return found;
			}
			return null;
		}
	}

	/// <summary> Кеш десериализации последнего JSON, чтобы не парсить каждый кадр. </summary>
	private string _lastDeserializedJson;
	private List<TruckJobMission> _lastDeserialized;

	/// <summary> Распарсенный список (host: «правда», client: из JSON). </summary>
	public IReadOnlyList<TruckJobMission> Missions
	{
		get
		{
			if ( !Networking.IsActive || Networking.IsHost )
				return _hostMissions;

			var json = MissionsJson;
			if ( _lastDeserialized is not null && _lastDeserializedJson == json )
				return _lastDeserialized;

			_lastDeserialized = TryDeserialize( json ) ?? new List<TruckJobMission>();
			_lastDeserializedJson = json;
			return _lastDeserialized;
		}
	}

	protected override void OnStart()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		EnsureFilledHost();
		PushHostStateToSync();
	}

	protected override void OnUpdate()
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;

		var mutated = ExpireOldMissionsHost();
		mutated |= EnsureFilledHost();
		if ( mutated )
			PushHostStateToSync();
	}

	private bool ExpireOldMissionsHost()
	{
		var now = (float)Time.Now;
		var removed = _hostMissions.RemoveAll( m => m is null || m.ExpiresAtHost <= now );
		return removed > 0;
	}

	private bool EnsureFilledHost()
	{
		var added = false;
		while ( _hostMissions.Count < MissionSlotCount )
		{
			_hostMissions.Add( CreateRandomMissionHost() );
			added = true;
		}
		return added;
	}

	private static TruckJobMission CreateRandomMissionHost()
	{
		var entry = TruckCargoCatalog.RandomEntry();
		var props = Random.Shared.Int( entry.MinProps, entry.MaxProps );
		var distanceKm = MathF.Round( Random.Shared.Float( MinDistanceKm, MaxDistanceKm ), 1 );
		var lifetime = Random.Shared.Float( MissionMinLifetimeSeconds, MissionMaxLifetimeSeconds );
		var payout = entry.PricePerProp * props + (long)MathF.Round( distanceKm * DollarsPerKm );

		return new TruckJobMission
		{
			Id = Guid.NewGuid(),
			CargoId = entry.Id,
			CargoName = entry.Name,
			PropCount = props,
			DistanceKm = distanceKm,
			Payout = payout,
			ExpiresAtHost = (float)Time.Now + lifetime
		};
	}

	private void PushHostStateToSync()
	{
		MissionsJson = SerializeForSync( _hostMissions );
		Revision++;
	}

	private static string SerializeForSync( List<TruckJobMission> source )
	{
		try
		{
			return JsonSerializer.Serialize( source );
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to serialize missions" );
			return "[]";
		}
	}

	private static List<TruckJobMission> TryDeserialize( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) )
			return new List<TruckJobMission>();

		try
		{
			return JsonSerializer.Deserialize<List<TruckJobMission>>( json ) ?? new List<TruckJobMission>();
		}
		catch ( Exception e )
		{
			Log.Warning( e, "TruckJobBoard: failed to deserialize MissionsJson" );
			return new List<TruckJobMission>();
		}
	}

	/// <summary>
	/// Клиент вызывает, когда хочет забрать заказ. На хосте проверяем, что заказ ещё в пуле, и удаляем —
	/// «первый успел — забрал». Реальная логика начала миссии будет добавлена позже.
	/// </summary>
	[Rpc.Host]
	public void ClaimMissionRpc( Guid missionId )
	{
		if ( Networking.IsActive && !Networking.IsHost )
			return;
		if ( missionId == Guid.Empty )
			return;

		var caller = Rpc.Caller;
		if ( caller is null )
			return;

		var pd = PlayerData.For( caller );
		if ( pd is not { IsValid: true } )
			return;
		if ( pd.JobTitle != GameManager.TruckDriverJobTitle )
			return;

		var idx = _hostMissions.FindIndex( m => m is not null && m.Id == missionId );
		if ( idx < 0 )
			return;

		_hostMissions.RemoveAt( idx );
		EnsureFilledHost();
		PushHostStateToSync();
	}
}
