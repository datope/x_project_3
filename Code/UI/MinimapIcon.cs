using Sandbox;
using System.Collections.Generic;

namespace Sandbox.UI
{
	[Title( "Minimap Icon" )]
	[Category( "UI" )]
	[Icon( "place" )]
	public sealed class MinimapIcon : Component
	{
		// Статический список всех иконок на карте
		public static List<MinimapIcon> All { get; set; } = new();

		[Property] public string IconPath { get; set; } = "ui/icons/wrench.png"; // По умолчанию гаечный ключ или что-то подобное
		[Property, Range(0.1f, 2f)] public float IconScale { get; set; } = 1f;

		protected override void OnEnabled()
		{
			All.Add( this );
		}

		protected override void OnDisabled()
		{
			All.Remove( this );
		}
	}
}
