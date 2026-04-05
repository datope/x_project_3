using System;
namespace Sandbox.Database;

public sealed class NotFoundException : Exception
{
	public NotFoundException()
	{
	}

	public NotFoundException( string message ) : base( message )
	{
	}
}
