using System;

namespace Sandbox;

public class LazySingleton<T> where T : LazySingleton<T>
{
	[SkipHotload]
	private static readonly Lazy<LazySingleton<T>> _instance = new( () => new() );

	public static LazySingleton<T> Instance => _instance.Value;
}
