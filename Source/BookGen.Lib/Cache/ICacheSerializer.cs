using System.Diagnostics.CodeAnalysis;

namespace BookGen.Lib.Cache;

public interface ICacheSerializer<T>
{
    void Serialize(T data, BinaryWriter target);
    bool TryDeserialize(BinaryReader source, [NotNullWhen(true)] out T? value);
}
