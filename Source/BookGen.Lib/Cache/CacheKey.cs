//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Buffers.Text;

namespace BookGen.Lib.Cache;

public sealed record class CacheKey
{

    internal CacheKey(ulong value)
    {
        Value = value;
    }

    internal ulong Value { get; }

    public override string ToString() 
        => Base64.EncodeToString(BitConverter.GetBytes(Value));
}
