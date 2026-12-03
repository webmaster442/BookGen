//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;

namespace BookGen.Lib.Cache;

public interface ICacheSerializer<T>
{
    void Serialize(T data, BinaryWriter target);
    bool TryDeserialize(BinaryReader source, [NotNullWhen(true)] out T? value);
}
