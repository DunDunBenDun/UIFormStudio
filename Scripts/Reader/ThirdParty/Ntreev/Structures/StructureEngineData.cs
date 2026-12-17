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

using System.IO;

namespace UIFormStudio.ThirdParty.Ntreev.Structures
{
    class StructureEngineData : Properties
    {
        public StructureEngineData(PsdReader reader)
        {
            int length = reader.ReadInt32();
            if (length < 0 || length > reader.Length - reader.Position) throw new InvalidDataException("Invalid PSD text data length.");
            var properties = new UIFormStudio.Psd.PsdEngineData(reader.ReadBytes(length)).Read() as IProperties;
            if (properties == null) throw new InvalidDataException("PSD text engine data must be a dictionary.");
            foreach (var pair in properties) this[pair.Key] = pair.Value;
        }
    }
}