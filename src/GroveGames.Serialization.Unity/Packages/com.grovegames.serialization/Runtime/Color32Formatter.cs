using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace GroveGames.Serialization.Unity
{
    [NoAutoStaticsCleanup]
    public sealed class Color32Formatter : IFormatter<Color32>
    {
        private static readonly FieldTable s_fields = new("r", "g", "b", "a");

        public void Write<TWriter>(ref TWriter writer, Color32 value) where TWriter : struct, IFormatWriter
        {
            writer.BeginObject(4);
            writer.WriteField(s_fields[0]);
            writer.WriteInt32(value.r);
            writer.WriteField(s_fields[1]);
            writer.WriteInt32(value.g);
            writer.WriteField(s_fields[2]);
            writer.WriteInt32(value.b);
            writer.WriteField(s_fields[3]);
            writer.WriteInt32(value.a);
            writer.EndObject();
        }

        public Color32 Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader
        {
            if (reader.Peek() == TokenType.Null)
            {
                reader.Skip();
                return default;
            }

            var r = 0;
            var g = 0;
            var b = 0;
            var a = 0;
            reader.ReadObjectStart();

            var index = -1;

            while (reader.TryReadNextField(s_fields, ref index))
            {
                switch (index)
                {
                    case 0:
                        r = reader.ReadInt32();
                        break;
                    case 1:
                        g = reader.ReadInt32();
                        break;
                    case 2:
                        b = reader.ReadInt32();
                        break;
                    case 3:
                        a = reader.ReadInt32();
                        break;
                    default:
                        reader.Skip();
                        break;
                }
            }

            return new Color32(ToByte(r), ToByte(g), ToByte(b), ToByte(a));
        }

        private static byte ToByte(int value)
        {
            if (value < byte.MinValue || value > byte.MaxValue)
            {
                throw new FormatException($"A Color32 channel is {value}, outside 0 to 255.");
            }

            return (byte)value;
        }

        public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer)
            where TReader : struct, IFormatReader
            where TWriter : struct, IFormatWriter
        {
            Write(ref writer, Read(ref reader));
        }
    }
}
