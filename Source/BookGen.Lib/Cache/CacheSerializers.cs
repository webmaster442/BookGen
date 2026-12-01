//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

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
            try
            {
                value = new ImageResult
                {
                    ImageType = (ImageType)source.ReadInt32(),
                    OriginalName = source.ReadString(),
                    Data = source.ReadString(),
                    CanbeCached = true,
                };
                return true;
            }
            catch (Exception)
            {
                value = null;
                return false;
            }
        }
    }
}
