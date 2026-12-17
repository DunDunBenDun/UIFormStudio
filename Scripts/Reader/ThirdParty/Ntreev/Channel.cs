//Released under the MIT License.
//
//Copyright (c) 2015 Ntreev Soft co., Ltd.
//
//Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated 
//documentation files (the "Software"), to deal in the Software without restriction, including without limitation the 
//rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit 
//persons to whom the Software is furnished to do so, subject to the following conditions:
//
//The above copyright notice and this permission notice shall be included in all copies or substantial portions of the 
//Software.
//
//THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE 
//WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR 
//COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR 
//OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

using System;
using System.Collections.Generic;
using System.IO;

namespace UIFormStudio.ThirdParty.Ntreev
{
    class Channel : IChannel
    {
        private byte[] data;
        private ChannelType type;
        private int height;
        private int width;
        private int[] rlePackLengths;
        private float opacity = 1.0f;
        private long size;

        public Channel(ChannelType type, int width, int height, long size)
        {
            this.type = type;
            this.width = width;
            this.height = height;
            this.size = size;
        }

        public Channel()
        {
            
        }

        public byte[] Data
        {
            get { return this.data; }
        }

        public ChannelType Type
        {
            get { return this.type; }
            set { this.type = value; }
        }

        public void ReadHeader(PsdReader reader, CompressionType compressionType)
        {
            if (compressionType != CompressionType.RLE)
                return;

            this.rlePackLengths = new int[this.height];
            if (reader.Version == 1)
            {
                for (int i = 0; i < this.height; i++)
                {
                    this.rlePackLengths[i] = reader.ReadUInt16();
                }
            }
            else
            {
                for (int i = 0; i < this.height; i++)
                {
                    this.rlePackLengths[i] = reader.ReadInt32();
                }
            }
        }

        public void Read(PsdReader reader, int bpp, CompressionType compressionType)
        {
            switch (compressionType)
            {
                case CompressionType.Raw:
                    this.ReadData(reader, bpp, compressionType, null);
                    return;

                case CompressionType.RLE:
                    this.ReadData(reader, bpp, compressionType, this.rlePackLengths);
                    return;

                case CompressionType.Zip:
                case CompressionType.ZipPrediction:
                    int length = checked(PsdUtility.DepthToPitch(bpp, width) * height);
                    int packedLength = checked((int)(size > 0 ? size - 2 : reader.Length - reader.Position));
                    data = PsdCompression.Inflate(reader.ReadBytes(packedLength), length);
                    if (compressionType == CompressionType.ZipPrediction) PsdCompression.UndoPrediction(data, width, height, bpp);
                    return;

                default:
                    throw new NotSupportedException("Unsupported PSD compression: " + compressionType);
            }
        }

        public int Width
        {
            get { return this.width; }
            set { this.width = value; }
        }

        public int Height
        {
            get { return this.height; }
            set { this.height = value; }
        }

        public float Opacity
        {
            get { return this.opacity; }
            set { this.opacity = value; }
        }

        public long Size
        {
            get { return this.size; }
            set { this.size = value; }
        }

        private void ReadData(PsdReader reader, int bps, CompressionType compressionType, int[] rlePackLengths)
        {
            int length = PsdUtility.DepthToPitch(bps, this.width);
            this.data = new byte[checked(length * this.height)];
            switch (compressionType)
            {
                case CompressionType.Raw:
                    if (reader.Read(this.data, 0, this.data.Length) != this.data.Length) throw new EndOfStreamException();
                    break;

                case CompressionType.RLE:
                    for (int i = 0; i < this.height; i++)
                    {
                        byte[] buffer = new byte[rlePackLengths[i]];
                        byte[] dst = new byte[length];
                        reader.Read(buffer, 0, rlePackLengths[i]);
                        DecodeRLE(buffer, dst, rlePackLengths[i], length);
                        for (int j = 0; j < length; j++)
                        {
                            this.data[(i * length) + j] = dst[j];
                        }
                    }
                    break;
            }
        }

        internal void SetData(byte[] value) { data = value; }

        private static void DecodeRLE(byte[] source, byte[] destination, int packedLength, int unpackedLength)
        {
            int input = 0, output = 0;
            while (input < packedLength && output < unpackedLength)
            {
                int control = unchecked((sbyte)source[input++]);
                if (control == -128) continue;
                int count = control < 0 ? 1 - control : control + 1;
                int consumed = control < 0 ? 1 : count;
                if (input + consumed > packedLength || output + count > unpackedLength)
                    throw new InvalidDataException("Invalid PSD RLE run.");
                if (control < 0)
                {
                    byte value = source[input++];
                    for (int i = 0; i < count; i++) destination[output++] = value;
                }
                else
                {
                    Buffer.BlockCopy(source, input, destination, output, count);
                    input += count;
                    output += count;
                }
            }
            if (output != unpackedLength) throw new InvalidDataException("Truncated PSD RLE row.");
        }
    }
}

