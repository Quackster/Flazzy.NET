using Flazzy.IO;
using Flazzy.Records;
using System;
using System.IO;

namespace Flazzy.Tags
{
    public class DefineBitsLosslessTag : TagItem
    {
        public ushort Id { get; set; }
        public ushort Width { get; set; }
        public ushort Height { get; set; }
        public byte ColorTableSize { get; }
        public BitmapFormat Format { get; set; }
        public byte[] CompressedData { get; set; }

        public int Version { get { return Kind == TagKind.DefineBitsLossless ? 1 : 2; } }

        public DefineBitsLosslessTag(byte version)
            : base(version == 1 ? TagKind.DefineBitsLossless : TagKind.DefineBitsLossless2)
        {
            CompressedData = new byte[0];
        }
        public DefineBitsLosslessTag(HeaderRecord header, FlashReader input)
            : base(header)
        {
            Id = input.ReadUInt16();
            byte formatByte = input.ReadByte();
            switch (formatByte)
            {
                case 3:
                    Format = BitmapFormat.ColorMap8;
                    break;
                case 4:
                    if (Version == 1)
                        Format = BitmapFormat.Rgb15;
                    else
                        throw new InvalidDataException("Invalid bitmap format.");
                    break;
                case 5:
                    Format = BitmapFormat.Rgb32;
                    break;
                default:
                    throw new InvalidDataException("Invalid bitmap format.");
            }

            Width = input.ReadUInt16();
            Height = input.ReadUInt16();

            if (Format == BitmapFormat.ColorMap8)
                ColorTableSize = input.ReadByte();

            CompressedData = input.ReadBytes(header.Length - GetHeaderSize());
        }

        private int GetHeaderSize()
        {
            int size = 0;
            size += sizeof(ushort);
            size += sizeof(byte);
            size += sizeof(ushort);
            size += sizeof(ushort);
            if (Format == BitmapFormat.ColorMap8)
            {
                size += sizeof(byte);
            }
            return size;
        }

        public override int GetBodySize()
        {
            int size = 0;
            size += GetHeaderSize();
            size += CompressedData.Length;
            return size;
        }
        protected override void WriteBodyTo(FlashWriter output)
        {
            byte format;
            switch (Format)
            {
                case BitmapFormat.ColorMap8:
                    format = 3;
                    break;
                case BitmapFormat.Rgb15:
                    if (Version == 1)
                    {
                        format = 4;
                    }
                    else if (Version == 2)
                    {
                        throw new Exception(BitmapFormat.Rgb15 + " is only supported on " + nameof(DefineBitsLosslessTag) + " version 1.");
                    }
                    else
                    {
                        throw new InvalidDataException("Invalid bitmap format.");
                    }
                    break;
                case BitmapFormat.Rgb32:
                    format = 5;
                    break;
                default:
                    throw new InvalidDataException("Invalid bitmap format.");
            }

            output.Write(Id);
            output.Write(format);
            output.Write(Width);
            output.Write(Height);
            if (Format == BitmapFormat.ColorMap8)
            {
                output.Write(ColorTableSize);
            }
            output.Write(CompressedData);
        }
    }
}
