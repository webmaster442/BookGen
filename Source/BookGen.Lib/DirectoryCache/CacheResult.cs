//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.DirectoryCache;

public readonly union CacheResult<T>(CacheResult<T>.Error, CacheResult<T>.Success)
{
    public sealed record Success(T Value);

    public sealed record Error(string Message);
}
