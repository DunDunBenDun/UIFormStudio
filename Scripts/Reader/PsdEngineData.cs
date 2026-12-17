using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UIFormStudio.ThirdParty.Ntreev;

namespace UIFormStudio.Psd
{
    internal sealed class PsdEngineData
    {
        private readonly byte[] bytes;
        private int position;
        internal PsdEngineData(byte[] bytes) { this.bytes = bytes; }

        internal object Read(int depth = 0)
        {
            if (depth > 256) throw new InvalidDataException("PSD text dictionary is too deeply nested.");
            Space();
            if (position >= bytes.Length) throw new EndOfStreamException("Truncated PSD text dictionary.");
            byte current = bytes[position++];
            if (current == '<' && Take('<'))
            {
                var dictionary = new Properties();
                Space();
                while (!Take('>'))
                {
                    if (!Take('/')) throw new InvalidDataException("Invalid PSD text dictionary key.");
                    string key = Token();
                    dictionary[key] = Read(depth + 1);
                    Space();
                }
                if (!Take('>')) throw new InvalidDataException("Invalid PSD text dictionary end.");
                return dictionary;
            }
            if (current == '[')
            {
                var values = new ArrayList();
                Space();
                while (!Take(']')) { values.Add(Read(depth + 1)); Space(); }
                return values;
            }
            if (current == '(') return ReadString();
            position--;
            string token = Token();
            if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int integer)) return integer;
            if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) return number;
            if (bool.TryParse(token, out bool boolean)) return boolean;
            if (token == "null") return null;
            return token;
        }

        private string ReadString()
        {
            var buffer = new List<byte>();
            int level = 1;
            while (position < bytes.Length)
            {
                byte value = bytes[position++];
                if (value == 92)
                {
                    if (position >= bytes.Length) break;
                    value = bytes[position++];
                    if (value >= '0' && value <= '7')
                    {
                        int octal = value - '0';
                        for (int i = 0; i < 2 && position < bytes.Length && bytes[position] >= '0' && bytes[position] <= '7'; i++)
                            octal = octal * 8 + bytes[position++] - '0';
                        buffer.Add((byte)octal);
                        continue;
                    }
                    if (value == 'n') value = 10;
                    else if (value == 'r') value = 13;
                    else if (value == 't') value = 9;
                    else if (value == 'b') value = 8;
                    else if (value == 'f') value = 12;
                    else if (value == 13 || value == 10) { if (value == 13) Take((char)10); continue; }
                }
                else if (value == '(') level++;
                else if (value == ')' && --level == 0)
                {
                    byte[] data = buffer.ToArray();
                    return data.Length >= 2 && data[0] == 254 && data[1] == 255
                        ? Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2) : Encoding.UTF8.GetString(data);
                }
                buffer.Add(value);
            }
            throw new InvalidDataException("Unterminated PSD text string.");
        }

        private void Space() { while (position < bytes.Length && bytes[position] <= 32) position++; }
        private bool Take(char value)
        {
            if (position >= bytes.Length || bytes[position] != value) return false;
            position++;
            return true;
        }
        private string Token()
        {
            int start = position;
            while (position < bytes.Length && bytes[position] > 32 && bytes[position] != ']' && bytes[position] != '>') position++;
            if (position == start) throw new InvalidDataException("Invalid PSD text token.");
            return Encoding.ASCII.GetString(bytes, start, position - start);
        }
    }
}
