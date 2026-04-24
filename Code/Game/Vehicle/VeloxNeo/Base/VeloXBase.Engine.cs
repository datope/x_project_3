using Sandbox;
using System;
using System.Collections.Generic;
namespace VeloxNeo;

public abstract partial class VeloxNeoBase
{

	[Property, Feature( "Powertrain" )] public Engine Engine { get; set; }
	[Property, Feature( "Powertrain" )] public Clutch Clutch { get; set; }
	[Property, Feature( "Powertrain" )] public Transmission Transmission { get; set; }
	[Property, Feature( "Powertrain" )] public Differential Differential { get; set; }

	[Property, Feature( "Powertrain" )] public List<VeloxNeoWheel> MotorWheels { get; set; }

	private GameObject powertrainGameObject;

	[Button, Feature( "Powertrain" )]
	public void CreatePowertrain()
	{
		if ( MotorWheels is null || MotorWheels.Count == 0 )
		{
			if ( Wheels is not null && Wheels.Count > 0 )
				MotorWheels = new List<VeloxNeoWheel>( Wheels );
			else
				return;
		}
		using var undoScope = Scene.Editor?.UndoScope( "Create Powertrain" ).WithComponentCreations().WithGameObjectCreations().Push();
		if ( !powertrainGameObject.IsValid() )
		{
			powertrainGameObject = null;
		}
		powertrainGameObject ??= new GameObject( GameObject, true, "Powertrain" );

		if ( !Engine.IsValid() )
			Engine = new GameObject( powertrainGameObject, true, "Engine" ).GetOrAddComponent<Engine>();

		Engine.Controller = this;
		Engine.Inertia = VeloxNeoTune.Motor.Inertia;

		if ( !Clutch.IsValid() )
			Clutch = new GameObject( Engine.GameObject, true, "Clutch" ).GetOrAddComponent<Clutch>();

		Clutch.Controller = this;
		Clutch.Inertia = VeloxNeoTune.Coupling.Inertia;

		Engine.Output = Clutch;

		if ( !Transmission.IsValid() )
			Transmission = new GameObject( Clutch.GameObject, true, "Transmission" ).GetOrAddComponent<Transmission>();

		Transmission.Controller = this;
		Transmission.Inertia = VeloxNeoTune.Gearbox.Inertia;

		Clutch.Output = Transmission;

		// Сбрасываем зависший момент со всех колёс (лечит баг при смене AWD -> RWD)
		if ( Wheels != null )
		{
			foreach ( var w in Wheels )
			{
				if ( w.IsValid() )
				{
					w.DriveTorque = 0f;
					w.AutoSimulate = true;
				}
			}
		}

		if ( Differential.IsValid() )
		{
			Differential.GameObject.Destroy();
		}

		Differential = new TreeBuilder( Transmission, MotorWheels ).Root.Diff;

		Transmission.Output = Differential;

		Transmission.DNRShiftType = Transmission.AutomaticTransmissionDNRShiftType.Auto;

		//PowertrainWheels = Differential.Components.GetAll<WheelPowertrain>( FindMode.InDescendants ).ToList();

	}
}



internal class TreeNode
{
	internal TreeNode Left { get; set; }
	internal TreeNode Right { get; set; }
	public WheelPowertrain Item { get; set; }
	public Differential Diff { get; set; }
	public bool IsLeaf => Left == null && Right == null;
}

internal class TreeBuilder
{
	internal TreeNode Root { get; private set; }

	internal TreeBuilder( PowertrainComponent parent, List<VeloxNeoWheel> items )
	{
		if ( items == null || items.Count == 0 )
			throw new ArgumentException( "Items list cannot be null or empty." );

		Root = BuildTree( parent, items, 0, items.Count - 1 );
	}

	private static TreeNode BuildTree( PowertrainComponent parent, List<VeloxNeoWheel> items, int start, int end )
	{
		if ( start > end )
			return null;

		if ( start == end )
		{

			var leaf = new TreeNode() { Item = new GameObject( parent.GameObject, true, $"Wheel {items[start].GameObject.Name}" ).GetOrAddComponent<WheelPowertrain>() };
			leaf.Item.Controller = parent.Controller;
			leaf.Item.Wheel = items[start];
			leaf.Item.Inertia = VeloxNeoTune.PowertrainRuntime.WheelPowertrainInertia;
			if ( parent is Differential parentDiff )
			{
				if ( (start + 1) % 2 == 0 )
					parentDiff.OutputB = leaf.Item;
				else
					parentDiff.Output = leaf.Item;
			}
			else
			{
				parent.Output = leaf.Item;
			}

			return leaf;
		}

		int mid = (start + end) / 2;
		var diff = new GameObject( parent.GameObject, true, "Differential" ).GetOrAddComponent<Differential>();
		diff.Controller = parent.Controller;
		diff.Inertia = VeloxNeoTune.PowertrainRuntime.DifferentialInertia;
		var node = new TreeNode
		{
			Left = BuildTree( diff, items, start, mid ),
			Right = BuildTree( diff, items, mid + 1, end ),
			Diff = diff
		};
		// Листья уже повесили WheelPowertrain на diff.Output / OutputB. Нельзя затирать null-ами:
		// node.Left.Diff у листа null — иначе момент с КПП никуда не уходит (Σ DriveTorque = 0).
		diff.Output = node.Left.IsLeaf ? node.Left.Item : node.Left.Diff;
		diff.OutputB = node.Right.IsLeaf ? node.Right.Item : node.Right.Diff;
		return node;
	}
}
