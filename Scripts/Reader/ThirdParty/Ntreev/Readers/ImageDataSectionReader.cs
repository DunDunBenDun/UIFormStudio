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
using System.Linq;
using System.Text;

namespace UIFormStudio.ThirdParty.Ntreev.Readers
{
    class ImageDataSectionReader : LazyValueReader<Channel[]>
    {
        public ImageDataSectionReader(PsdReader reader, PsdDocument document)
            : base(reader, document)
        {

        }

        protected override long OnLengthGet(PsdReader reader)
        {
            return reader.Length - reader.Position;
        }

        protected override void ReadValue(PsdReader reader, object userData, out Channel[] value)
        {
            //using (MemoryStream stream = new MemoryStream(reader.ReadBytes((int)this.Length)))
            //using (PsdReader r = new PsdReader(stream, reader.Resolver, reader.Uri))
            //{
            //    r.Version = reader.Version;
            //    value = ReadValue(r, userData as PsdDocument);
            //}
            value = ReadValue(reader, userData as PsdDocument);
        }

        private static Channel[] ReadValue(PsdReader reader, PsdDocument document)
        {
            int channelCount = document.FileHeaderSection.NumberOfChannels;
            int width = document.Width;
            int height = document.Height;
            int depth = document.FileHeaderSection.Depth;

            CompressionType compressionType = (CompressionType)reader.ReadInt16();

            ChannelType[] types = new ChannelType[] { ChannelType.Red, ChannelType.Green, ChannelType.Blue, ChannelType.Alpha };
            Channel[] channels = new Channel[channelCount];

            for (int i = 0; i < channels.Length; i++)
            {
                ChannelType type = i < types.Length ? types[i] : ChannelType.Mask;
                if (document.FileHeaderSection.ColorMode == ColorMode.GrayScale && i == 1) type = ChannelType.Alpha;
                channels[i] = new Channel(type, width, height, 0);
                channels[i].ReadHeader(reader, compressionType);
            }

            if (compressionType == CompressionType.Zip || compressionType == CompressionType.ZipPrediction)
            {
                int channelLength = checked(PsdUtility.DepthToPitch(depth, width) * height);
                byte[] image = PsdCompression.Inflate(reader.ReadBytes(checked((int)(reader.Length - reader.Position))), checked(channelLength * channelCount));
                for (int i = 0; i < channels.Length; i++)
                {
                    byte[] data = new byte[channelLength];
                    Buffer.BlockCopy(image, i * channelLength, data, 0, channelLength);
                    if (compressionType == CompressionType.ZipPrediction) PsdCompression.UndoPrediction(data, width, height, depth);
                    channels[i].SetData(data);
                }
            }
            else
            {
                foreach (var channel in channels) channel.Read(reader, depth, compressionType);
            }
            return channels.OrderBy(item => item.Type).ToArray();
        }
    }
}
