using System;
using System.Collections.Generic;
using System.Text;

namespace Sandbox;

public static class StringExtension
{
	public static string ToAppropriateName( this string name, char replacement = '_' )
	{
		var result = new StringBuilder();
		foreach ( var c in name )
		{
			if ( char.IsLetterOrDigit( c ) || c == '.' || c == '-' || c == '_' )
			{
				result.Append( c );
			}
			else
			{
				result.Append( replacement );
			}
		}
		return result.ToString();
	}
}
