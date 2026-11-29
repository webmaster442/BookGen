namespace BookGen.Lib.Cache;

public interface ICacheSerializer<T>
{
    void Serialize(T data, BinaryWriter target);
    T Deserialize(BinaryReader source);
}
