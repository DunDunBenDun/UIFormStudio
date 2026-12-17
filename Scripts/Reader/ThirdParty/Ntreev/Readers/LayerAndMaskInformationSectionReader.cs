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

using UIFormStudio.ThirdParty.Ntreev.Readers.LayerAndMaskInformation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UIFormStudio.ThirdParty.Ntreev.Readers
{
    class LayerAndMaskInformationSectionReader : LazyValueReader<LayerAndMaskInformationSection>
    {
        public LayerAndMaskInformationSectionReader(PsdReader reader, PsdDocument document)
            : base(reader, document)
        {
            
        }

        protected override void ReadValue(PsdReader reader, object userData, out LayerAndMaskInformationSection value)
        {
            PsdDocument document = userData as PsdDocument;

            LayerInfoReader layerInfo = new LayerInfoReader(reader, document);

            if (reader.Position + 4 >= this.EndPosition)
            {
                value = new LayerAndMaskInformationSection(layerInfo, null, new Properties());
            }
            else
            {
                GlobalLayerMaskInfoReader globalLayerMask = new GlobalLayerMaskInfoReader(reader);
                if (document.Depth > 8 && layerInfo.Length == 0)
                {
                    long resourceStart = reader.Position;
                    while (reader.Position + 12 <= EndPosition)
                    {
                        reader.ValidateSignature(true);
                        string key = reader.ReadType();
                        long length = reader.Version == 2 && (key == "Lr16" || key == "Lr32" || key == "Layr")
                            ? reader.ReadInt64() : reader.ReadUInt32();
                        long next = checked(reader.Position + ((length + 3) & ~3L));
                        if (length < 0 || next > EndPosition) throw new InvalidDataException("Invalid high-depth PSD layer block.");
                        if ((document.Depth == 16 && key == "Lr16") || (document.Depth == 32 && key == "Lr32"))
                        {
                            layerInfo = new LayerInfoReader(reader, length, document);
                            break;
                        }
                        reader.Position = next;
                    }
                    reader.Position = resourceStart;
                }
                DocumentResourceReader documentResource = new DocumentResourceReader(reader, this.EndPosition - reader.Position);

                value = new LayerAndMaskInformationSection(layerInfo, globalLayerMask, documentResource);
            }
        }
    }
}

