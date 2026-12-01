using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace GameSync.Launchers;

static class SteamAppInfo
{
    const uint Version27 = 0x07564427;
    const uint Version28 = 0x07564428;
    const uint Version29 = 0x07564429;

    const byte TypeObject = 0x00;
    const byte TypeString = 0x01;
    const byte TypeInt32 = 0x02;
    const byte TypeFloat32 = 0x03;
    const byte TypePointer = 0x04;
    const byte TypeWideString = 0x05;
    const byte TypeColor = 0x06;
    const byte TypeUInt64 = 0x07;
    const byte TypeEnd = 0x08;
    const byte TypeInt64 = 0x0A;
    const byte TypeEndAlt = 0x0B;

    public static Dictionary<uint, KeyValue> ReadFile(string path, IReadOnlySet<uint> appIds) =>
        Read(File.ReadAllBytes(path), appIds);

    static Dictionary<uint, KeyValue> Read(byte[] data, IReadOnlySet<uint> appIds)
    {
        var reader = new Reader(data);
        var magic = reader.UInt32();
        if (magic is not (Version27 or Version28 or Version29))
            throw new InvalidDataException($"Versión de appinfo.vdf no soportada: 0x{magic:X8}");

        reader.UInt32();
        string[]? strings = null;
        if (magic >= Version29) strings = ReadStringTable(data, checked((int)reader.Int64()));

        var result = new Dictionary<uint, KeyValue>();
        while (reader.Remaining >= 4)
        {
            var appId = reader.UInt32();
            if (appId == 0) break;

            var size = checked((int)reader.UInt32());
            var entryEnd = reader.Position + size;
            if (appIds.Contains(appId))
            {
                reader.Skip(4 + 4 + 8 + 20 + 4 + (magic >= Version28 ? 20 : 0));
                var root = ReadObject(ref reader, "", strings);
                result[appId] = root["appinfo"] ?? root;
                if (result.Count == appIds.Count) break;
            }
            reader.Position = entryEnd;
        }
        return result;
    }

    static KeyValue ReadObject(ref Reader reader, string key, string[]? strings)
    {
        var node = new KeyValue(key);
        while (true)
        {
            var type = reader.Byte();
            if (type is TypeEnd or TypeEndAlt) return node;

            var name = strings != null ? strings[reader.Int32()] : reader.CString();
            node.Children.Add(type switch
            {
                TypeObject => ReadObject(ref reader, name, strings),
                TypeString => new KeyValue(name, reader.CString()),
                TypeInt32 or TypePointer or TypeColor => new KeyValue(name, reader.Int32().ToString(CultureInfo.InvariantCulture)),
                TypeFloat32 => new KeyValue(name, reader.Float32().ToString(CultureInfo.InvariantCulture)),
                TypeWideString => new KeyValue(name, reader.WideCString()),
                TypeUInt64 => new KeyValue(name, reader.UInt64().ToString(CultureInfo.InvariantCulture)),
                TypeInt64 => new KeyValue(name, reader.Int64().ToString(CultureInfo.InvariantCulture)),
                _ => throw new InvalidDataException($"Tipo desconocido 0x{type:X2} en appinfo.vdf"),
            });
        }
    }

    static string[] ReadStringTable(byte[] data, int offset)
    {
        var reader = new Reader(data) { Position = offset };
        var strings = new string[checked((int)reader.UInt32())];
        for (var i = 0; i < strings.Length; i++) strings[i] = reader.CString();
        return strings;
    }

    struct Reader(byte[] data)
    {
        readonly byte[] data = data;

        public int Position { get; set; }
        public readonly int Remaining => data.Length - Position;

        public void Skip(int count) => Position += count;
        public byte Byte() => data[Position++];
        public int Int32() => BinaryPrimitives.ReadInt32LittleEndian(Take(4));
        public uint UInt32() => BinaryPrimitives.ReadUInt32LittleEndian(Take(4));
        public long Int64() => BinaryPrimitives.ReadInt64LittleEndian(Take(8));
        public ulong UInt64() => BinaryPrimitives.ReadUInt64LittleEndian(Take(8));
        public float Float32() => BinaryPrimitives.ReadSingleLittleEndian(Take(4));

        public string CString()
        {
            var end = Array.IndexOf(data, (byte)0, Position);
            if (end < 0) throw new InvalidDataException("appinfo.vdf truncado");
            var s = Encoding.UTF8.GetString(data, Position, end - Position);
            Position = end + 1;
            return s;
        }

        public string WideCString()
        {
            var start = Position;
            while (Position + 1 < data.Length && (data[Position] != 0 || data[Position + 1] != 0)) Position += 2;
            var s = Encoding.Unicode.GetString(data, start, Position - start);
            Position += 2;
            return s;
        }

        ReadOnlySpan<byte> Take(int count)
        {
            if (Position + count > data.Length) throw new EndOfStreamException("appinfo.vdf truncado");
            var span = new ReadOnlySpan<byte>(data, Position, count);
            Position += count;
            return span;
        }
    }
}
