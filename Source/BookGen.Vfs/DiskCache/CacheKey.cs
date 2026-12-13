//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Buffers.Text;
using System.Text;

namespace BookGen.Vfs.DiskCache;

public sealed record class CacheKey
{
    internal CacheKey(ulong value)
    {
        Value = value;
    }

    internal ulong Value { get; }

    public override string ToString()
        => Base64.EncodeToString(BitConverter.GetBytes(Value));


    public static CacheKeyBuilder Builder { get; } = new CacheKeyBuilder();

    public sealed class CacheKeyBuilder
    {
        private const ulong Ofset = 0xcbf29ce484222325;
        private const ulong Prime = 0x00000100000001b3;

        private ulong _hash;

        public CacheKeyBuilder()
        {
            _hash = Ofset;
        }

        public CacheKeyBuilder New()
        {
            _hash = Ofset;
            return this;
        }

        private void AppendData(ReadOnlySpan<byte> data)
        {
            foreach (byte b in data)
            {
                _hash ^= b;
                _hash *= Prime;
            }
        }

        public CacheKeyBuilder Append(CacheKey cacheKey)
        {
            AppendData(BitConverter.GetBytes(cacheKey.Value));
            return this;
        }

        public CacheKeyBuilder Append(string str)
        {
            var data = Encoding.UTF8.GetBytes(str);
            AppendData(data);
            AppendData(BitConverter.GetBytes(data.Length));
            return this;
        }

        public CacheKeyBuilder Append(byte[] data)
        {
            AppendData(data);
            AppendData(BitConverter.GetBytes(data.Length));
            return this;
        }

        public CacheKeyBuilder Append(ReadOnlySpan<byte> data)
        {
            AppendData(data);
            AppendData(BitConverter.GetBytes(data.Length));
            return this;
        }

        public CacheKeyBuilder Append(long value)
        {
            AppendData(BitConverter.GetBytes(value));
            return this;
        }

        public CacheKeyBuilder Append(int value)
        {
            AppendData(BitConverter.GetBytes(value));
            return this;
        }

        public CacheKeyBuilder Append(double value)
        {
            AppendData(BitConverter.GetBytes(value));
            return this;
        }

        public CacheKeyBuilder Append(float value)
        {
            AppendData(BitConverter.GetBytes(value));
            return this;
        }

        public CacheKeyBuilder Append(bool value)
        {
            AppendData(BitConverter.GetBytes(value));
            return this;
        }

        public CacheKeyBuilder Append<T>(T value) where T : struct, Enum
        {
            var name = Enum.GetName<T>(value) ?? throw new InvalidOperationException($"Invalid enum value: {value}");
            var data = Encoding.UTF8.GetBytes(name);
            Append(data);
            return this;
        }

        public CacheKey Build()
        {
            return new CacheKey(_hash);
        }
    }
}
