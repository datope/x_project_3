using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Sandbox.Services;

namespace Sandbox.Database.Storage;

/// <summary>
/// SHA256-based encryption for player data storage.
/// Uses SHA256-CTR stream cipher since s&amp;box sandbox blocks AES/HMAC/PBKDF2.
/// Encryption key is a random seed stored in s&amp;box cloud stats (unique per player).
/// Local key file serves as backup and enables editor tooling.
/// Format: [Magic(4)][Nonce(16)][KeyedHash(32)][CipherText]
/// </summary>
public static class StorageCrypto
{
	private static readonly byte[] Magic = [(byte)'R', (byte)'C', (byte)'D', (byte)'E'];
	private const int NonceSize = 16;
	private const int HashSize = 32;
	private static readonly byte[] DerivationSalt = Encoding.UTF8.GetBytes( "rcd_storage_v1" );

	private const string KeyStatName = "save_key_v1";
	private const string SaltStatName = "save_salt_v1";
	private const string KeyFileSuffix = "_key";
	private const string KeyDirectory = "/players/";


	[SkipHotload] private static readonly Dictionary<ulong, byte[]> CachedKeys = new();
	[SkipHotload] private static readonly Dictionary<ulong, byte[]> CachedSalts = new();

	/// <summary>
	/// Whether a derived key is cached for the given player.
	/// </summary>
	public static bool HasKey( ulong steamId ) => CachedKeys.ContainsKey( steamId );

	/// <summary>
	/// Checks whether the data starts with the encrypted magic header.
	/// </summary>
	public static bool IsEncrypted( in byte[] data )
	{
		if ( data == null || data.Length < Magic.Length )
			return false;

		for ( int i = 0; i < Magic.Length; i++ )
		{
			if ( data[i] != Magic[i] )
				return false;
		}

		return true;
	}

	#region Key Management

	/// <summary>
	/// Initialize encryption key for a player.
	/// Tries cloud stats first, then local key file, then generates a new key.
	/// Returns <c>true</c> if an existing key was loaded, <c>false</c> if a new key was generated.
	/// </summary>
	public static async Task<bool> InitializeKeyAsync( ulong steamId )
	{
		if ( CachedKeys.ContainsKey( steamId ) )
			return true;

		// 1. Try cloud stats
		try
		{
			await Stats.LocalPlayer.Refresh();
			var keyStat = Stats.LocalPlayer.Get( KeyStatName );
			var saltStat = Stats.LocalPlayer.Get( SaltStatName );
			if ( keyStat.LastValue > 0 && saltStat.LastValue > 0 )
			{
				CachedKeys[steamId] = DeriveKeyFromSeed( keyStat.LastValue, steamId );
				CachedSalts[steamId] = DeriveKeyFromSeed( saltStat.LastValue, steamId );
				//Log.Info( $"[StorageCrypto] Loaded cloud key for {steamId}" );
				return true;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( $"[StorageCrypto] Cloud stats fetch failed: {e.Message}" );
		}

		// 2. No key found anywhere — generate new
		await GenerateAndStoreKeyAsync( steamId );
		return false;
	}

	/// <summary>
	/// Generate a new random encryption key and store it in cloud stats + local file.
	/// </summary>
	public static async Task GenerateAndStoreKeyAsync( ulong steamId )
	{
		var keySeed = GenerateRandomSeed();
		var saltSeed = GenerateRandomSeed();

		CachedKeys[steamId] = DeriveKeyFromSeed( keySeed, steamId );
		CachedSalts[steamId] = DeriveKeyFromSeed( saltSeed, steamId );

		try
		{
			Stats.SetValue( KeyStatName, keySeed );
			Stats.SetValue( SaltStatName, saltSeed );
			Stats.Flush();
			//Log.Info( $"[StorageCrypto] Generated and stored cloud key for {steamId}" );
		}
		catch ( Exception e )
		{
			Log.Warning( $"[StorageCrypto] Cloud key store failed: {e.Message}" );
			Log.Warning( "[StorageCrypto] Key saved locally but NOT synced to cloud." );
		}
	}

	/// <summary>
	/// Load key from local file only (synchronous). Used by editor commands.
	/// </summary>
	public static bool TryLoadKeyFromLocal( ulong steamId )
	{
		if ( CachedKeys.ContainsKey( steamId ) )
			return true;

		if ( TryLoadLocalKey( steamId, out var keySeed, out var saltSeed ) )
		{
			CachedKeys[steamId] = DeriveKeyFromSeed( keySeed, steamId );
			CachedSalts[steamId] = DeriveKeyFromSeed( saltSeed, steamId );
			return true;
		}

		return false;
	}

	/// <summary>
	/// Generate a key and store locally only (synchronous). Used by editor commands.
	/// </summary>
	public static void GenerateKeyLocally( ulong steamId )
	{
		var keySeed = GenerateRandomSeed();
		var saltSeed = GenerateRandomSeed();

		CachedKeys[steamId] = DeriveKeyFromSeed( keySeed, steamId );
		CachedSalts[steamId] = DeriveKeyFromSeed( saltSeed, steamId );
		SaveKeyLocally( steamId, keySeed, saltSeed );
	}

	#endregion

	#region Encrypt / Decrypt

	/// <summary>
	/// Encrypt a JSON string into bytes with magic header.
	/// Key must be initialized via <see cref="InitializeKeyAsync"/> first.
	/// </summary>
	public static byte[] Encrypt( string json, ulong steamId )
	{
		if ( !CachedKeys.TryGetValue( steamId, out var key ) || !CachedSalts.TryGetValue( steamId, out var salt ) )
			throw new InvalidOperationException( $"Key not initialized for {steamId}. Call InitializeKeyAsync first." );

		var plainData = Encoding.UTF8.GetBytes( json );
		var nonce = GenerateNonce();

		var cipherText = ApplyKeystream( plainData, key, nonce );

		var hashInput = ConcatBytes( nonce, cipherText );
		var keyedHash = ComputeKeyedHash( salt, hashInput );

		var result = new byte[Magic.Length + NonceSize + HashSize + cipherText.Length];
		Buffer.BlockCopy( Magic, 0, result, 0, Magic.Length );
		Buffer.BlockCopy( nonce, 0, result, Magic.Length, NonceSize );
		Buffer.BlockCopy( keyedHash, 0, result, Magic.Length + NonceSize, HashSize );
		Buffer.BlockCopy( cipherText, 0, result, Magic.Length + NonceSize + HashSize, cipherText.Length );

		return result;
	}

	/// <summary>
	/// Decrypt bytes back to a JSON string. Returns null if the integrity check fails.
	/// Key must be initialized first.
	/// </summary>
	public static string Decrypt( byte[] package, ulong steamId )
	{
		if ( !CachedKeys.TryGetValue( steamId, out var key ) || !CachedSalts.TryGetValue( steamId, out var salt ) )
			return null;

		int headerSize = Magic.Length + NonceSize + HashSize;
		if ( package == null || package.Length < headerSize + 1 )
			return null;

		var nonce = new byte[NonceSize];
		var storedHash = new byte[HashSize];
		var cipherText = new byte[package.Length - headerSize];

		Buffer.BlockCopy( package, Magic.Length, nonce, 0, NonceSize );
		Buffer.BlockCopy( package, Magic.Length + NonceSize, storedHash, 0, HashSize );
		Buffer.BlockCopy( package, headerSize, cipherText, 0, cipherText.Length );

		var hashInput = ConcatBytes( nonce, cipherText );
		var computedHash = ComputeKeyedHash( salt, hashInput );

		if ( !ConstantTimeEquals( storedHash, computedHash ) )
			return null;

		var plainData = ApplyKeystream( cipherText, key, nonce );
		return Encoding.UTF8.GetString( plainData );
	}

	#endregion

	#region Key Derivation

	/// <summary>
	/// Derive a 32-byte key from a random seed using iterated SHA256 + SteamId.
	/// </summary>
	private static byte[] DeriveKeyFromSeed( double seed, ulong steamId )
	{
		var seedBytes = BitConverter.GetBytes( seed );
		var steamIdBytes = BitConverter.GetBytes( (long)steamId );
		var input = ConcatBytes( ConcatBytes( seedBytes, steamIdBytes ), DerivationSalt );

		using var sha = SHA256.Create();
		var result = sha.ComputeHash( input );
		for ( int i = 0; i < 10000; i++ )
		{
			result = sha.ComputeHash( ConcatBytes( result, input ) );
		}

		return result;
	}

	/// <summary>
	/// Generate a random seed as a safe positive integer for cloud stats storage.
	/// </summary>
	private static double GenerateRandomSeed()
	{
		var rng = Game.Random;

		long entropy = rng.Next( 1, int.MaxValue );
		entropy = (entropy << 20) ^ rng.Next( 1, int.MaxValue );
		entropy ^= DateTime.UtcNow.Ticks;
		entropy ^= (long)Game.SteamId;

		const long maxSafe = 1_000_000_000_000L;
		return ((entropy & 0x7FFFFFFFFFFFFFFFL) % maxSafe) + 1;
	}

	#endregion

	#region Local Key Storage

	private class KeySeeds
	{
		public double KeySeed { get; set; }
		public double SaltSeed { get; set; }
	}

	private static void SaveKeyLocally( ulong steamId, double keySeed, double saltSeed )
	{
		if ( !FileSystem.Data.DirectoryExists( KeyDirectory ) )
			FileSystem.Data.CreateDirectory( KeyDirectory );

		var keyPath = KeyDirectory + steamId + KeyFileSuffix;
		var data = new KeySeeds { KeySeed = keySeed, SaltSeed = saltSeed };
		FileSystem.Data.WriteAllText( keyPath, JsonSerializer.Serialize( data ) );
	}

	private static bool TryLoadLocalKey( ulong steamId, out double keySeed, out double saltSeed )
	{
		keySeed = 0;
		saltSeed = 0;

		var keyPath = KeyDirectory + steamId + KeyFileSuffix;
		if ( !FileSystem.Data.FileExists( keyPath ) )
			return false;

		try
		{
			var json = FileSystem.Data.ReadAllText( keyPath );
			var data = JsonSerializer.Deserialize<KeySeeds>( json );
			if ( data != null && data.KeySeed > 0 && data.SaltSeed > 0 )
			{
				keySeed = data.KeySeed;
				saltSeed = data.SaltSeed;
				return true;
			}
		}
		catch { }

		return false;
	}

	#endregion

	#region Crypto Primitives

	/// <summary>
	/// SHA256-CTR keystream XOR cipher.
	/// </summary>
	private static byte[] ApplyKeystream( byte[] data, byte[] key, byte[] nonce )
	{
		var result = new byte[data.Length];
		var blockInput = new byte[key.Length + nonce.Length + 4];

		Buffer.BlockCopy( key, 0, blockInput, 0, key.Length );
		Buffer.BlockCopy( nonce, 0, blockInput, key.Length, nonce.Length );

		int offset = 0;
		int counter = 0;

		using var sha = SHA256.Create();

		while ( offset < data.Length )
		{
			var counterBytes = BitConverter.GetBytes( counter );
			Buffer.BlockCopy( counterBytes, 0, blockInput, key.Length + nonce.Length, 4 );

			var keystreamBlock = sha.ComputeHash( blockInput );

			int bytesThisBlock = Math.Min( HashSize, data.Length - offset );
			for ( int i = 0; i < bytesThisBlock; i++ )
			{
				result[offset + i] = (byte)(data[offset + i] ^ keystreamBlock[i]);
			}

			offset += bytesThisBlock;
			counter++;
		}

		return result;
	}

	/// <summary>
	/// SHA256-based keyed hash (double hash to prevent length extension).
	/// </summary>
	private static byte[] ComputeKeyedHash( byte[] key, byte[] data )
	{
		using var sha = SHA256.Create();

		var innerInput = ConcatBytes( key, data );
		var innerHash = sha.ComputeHash( innerInput );

		var outerInput = ConcatBytes( key, innerHash );
		return sha.ComputeHash( outerInput );
	}

	private static bool ConstantTimeEquals( byte[] a, byte[] b )
	{
		if ( a.Length != b.Length ) return false;

		int diff = 0;
		for ( int i = 0; i < a.Length; i++ )
			diff |= a[i] ^ b[i];

		return diff == 0;
	}

	private static byte[] GenerateNonce()
	{
		var nonce = new byte[NonceSize];
		var rng = Game.Random;
		for ( int i = 0; i < NonceSize; i++ )
			nonce[i] = (byte)rng.Next( 256 );

		var timeBytes = BitConverter.GetBytes( DateTime.UtcNow.Ticks );
		for ( int i = 0; i < Math.Min( timeBytes.Length, NonceSize ); i++ )
			nonce[i] ^= timeBytes[i];

		return nonce;
	}

	private static byte[] ConcatBytes( byte[] a, byte[] b )
	{
		var result = new byte[a.Length + b.Length];
		Buffer.BlockCopy( a, 0, result, 0, a.Length );
		Buffer.BlockCopy( b, 0, result, a.Length, b.Length );
		return result;
	}

	#endregion
}
