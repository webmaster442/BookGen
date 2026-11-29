using System.Diagnostics.CodeAnalysis;

using BookGen.Lib.Rendering.Images;

namespace BookGen.Lib.Cache;

public static class CacheSerializers
{
    public static readonly ICacheSerializer<string> String = new StringCacheSerializer();

    public static readonly ICacheSerializer<ImageResult> ImageResult = new ImageResultSerializer();

    internal sealed class StringCacheSerializer : ICacheSerializer<string>
    {
        public void Serialize(string data, BinaryWriter target)
        {
            target.Write(data);
        }
        public bool TryDeserialize(BinaryReader source, [NotNullWhen(true)] out string? value)
        {
            value = source.ReadString();
            return true;
        }
    }

    internal sealed class ImageResultSerializer : ICacheSerializer<ImageResult>
    {
        public void Serialize(ImageResult data, BinaryWriter target)
        {
            target.Write((int)data.ImageType);
            target.Write(data.OriginalName);
            target.Write(data.Data);
        }

        public bool TryDeserialize(BinaryReader source, [NotNullWhen(true)] out ImageResult? value)
        {
            throw new NotImplementedException();
        }
    }
}
