using Sandbox.Database.Dto;

namespace Sandbox.Driving;

public sealed partial class Car
{
	/// <summary>
	/// Networked dirt level — only updated periodically to reduce traffic.
	/// Remote clients use this via <see cref="OnDirtAmountChanged"/> to apply the shader.
	/// </summary>
	[Saved, Sync, Property, Group( "Dirt" ), Range( 0, 1 ), Change( nameof( OnDirtAmountChanged ) )]
	public float DirtAmount { get; set; }

	private void OnDirtAmountChanged( float _, float value )
	{
		ApplyDirt( value );
	}

	/// <summary>
	/// Local accumulator — updated every tick, never triggers network sync.
	/// </summary>
	private float _localDirtAmount;

	private const float DirtAccumulationRate = 0.0000002f;
	private const float DirtSpeedThreshold = 100f;
	private const float DirtSaveInterval = 30f;

	/// <summary>
	/// How often (seconds) the synced property is pushed over the network.
	/// </summary>
	private const float DirtSyncInterval = 5f;

	/// <summary>
	/// How fast dirt is removed per second during washing (full wash ≈ 5s at max dirt).
	/// </summary>
	private const float WashSpeed = 0.2f;

	/// <summary>
	/// True while the car is being washed. Movement is blocked.
	/// </summary>
	public bool IsWashing { get; private set; }

	private TimeSince timeSinceLastDirtSave;
	private TimeSince timeSinceLastDirtSync;

	/// <summary>
	/// Call once when the car is created / loaded so the local accumulator
	/// starts from the persisted value.
	/// </summary>
	internal void InitDirt()
	{
		_localDirtAmount = DirtAmount;
		ApplyDirt( _localDirtAmount );
	}

	private void ApplyDirt( float amount )
	{
		if ( Application.IsHeadless )
			return;

		if ( !BodyRenderer.IsValid() )
			return;

		BodyRenderer.Attributes.Set( "DirtAmount", amount );
	}

	/// <summary>
	/// Called from OnFixedUpdate on the owner.
	/// Accumulates dirt locally and syncs / saves at intervals.
	/// </summary>
	internal void UpdateDirt()
	{
		if ( IsProxy )
			return;

		if ( !Controller.IsValid() )
			return;

		if ( IsWashing )
		{
			UpdateWashing();
			return;
		}

		// Accumulate locally — no network cost
		if ( Controller.TotalSpeed > DirtSpeedThreshold && Controller.IsOnGround )
		{
			var delta = Controller.TotalSpeed * DirtAccumulationRate * Time.Delta;
			_localDirtAmount = Math.Clamp( _localDirtAmount + delta, 0f, 1f );
		}

		// Push to network at a low rate
		if ( timeSinceLastDirtSync > DirtSyncInterval )
		{
			DirtAmount = _localDirtAmount;
			timeSinceLastDirtSync = 0f;
		}

		// Persist to inventory DTO even less often
		if ( timeSinceLastDirtSave > DirtSaveInterval && _localDirtAmount > 0f )
		{
			SaveDirtToInventory();
			timeSinceLastDirtSave = 0f;
		}
	}

	/// <summary>
	/// Begins a gradual wash. The car is immobilised until the wash finishes.
	/// Called from client (CarWashTrigger), routed to host.
	/// </summary>
	//[Rpc.Host]
	public void StartWashing()
	{
		if ( IsWashing || _localDirtAmount <= 0f )
			return;

		IsWashing = true;

		if ( Controller.IsValid() )
		{
			Controller.EngineIgnition = false;
			Controller.Handbrake = 1f;
			Controller.Body.Locking = new()
			{
				X = true,
				Y = true,
				Roll = true,
			};
		}
	}

	/// <summary>
	/// Called from <see cref="UpdateDirt"/> every tick while <see cref="IsWashing"/> is true.
	/// Gradually decreases dirt and unlocks the car when done.
	/// </summary>
	private void UpdateWashing()
	{
		_localDirtAmount = Math.Max( _localDirtAmount - WashSpeed * Time.Delta, 0f );


		if ( _localDirtAmount <= 0f )
		{
			FinishWashing();
		}
	}

	private void FinishWashing()
	{
		IsWashing = false;
		_localDirtAmount = 0f;
		DirtAmount = 0f;
		SaveDirtToInventory();

		if ( Controller.IsValid() )
		{
			Controller.EngineIgnition = true;
			Controller.Handbrake = 0f;
			Controller.Body.Locking = new();
		}

		using ( Rpc.FilterInclude( Owner ) )
			NotifyWashComplete();
	}

	//[Rpc.Broadcast]
	private void NotifyWashComplete()
	{
		ApplyDirt( 0f );
		Notification.Push( "Car Wash", "Your car is now clean!", NotificationType.Info, 3 );
	}

	private void SaveDirtToInventory()
	{
		//#if SERVER
		if ( Owner is null )
			return;

		var pData = PlayerData.For( Owner );
		if ( !pData.IsValid() )
			return;

		var dto = pData.FindVehicle( InventoryId );
		if ( dto is null )
			return;

		dto.DirtAmount = _localDirtAmount;
		pData.Save();
		//#endif
	}
}
