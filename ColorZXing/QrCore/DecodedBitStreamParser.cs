/* Portions adapted from ZXing.Net (Apache-2.0); see THIRD-PARTY-NOTICES.md. */
using System;
using System.Collections.Generic;
using System.Text;

namespace ColorZXing.QrCore
{
    // Numeric, alphanumeric, byte and ECI are the managed core's first production slice.
    internal static class DecodedBitStreamParser
    {
        private const string AlphaNumeric = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

        internal static QrParsedPayload Decode(byte[] bytes, Version version, ErrorCorrectionLevel ecLevel)
        {
            var bits = new BitSource(bytes);
            var text = new StringBuilder();
            var segments = new List<byte[]>(1);
            Encoding encoding = Encoding.Latin1;
            bool fnc1 = false;
            try
            {
                while (true)
                {
                    Mode mode = bits.available() < 4 ? Mode.TERMINATOR : Mode.forBits(bits.readBits(4));
                    switch (mode.Name)
                    {
                        case Mode.Names.TERMINATOR:
                            return new QrParsedPayload(text.ToString(), segments);
                        case Mode.Names.FNC1_FIRST_POSITION:
                        case Mode.Names.FNC1_SECOND_POSITION:
                            fnc1 = true;
                            break;
                        case Mode.Names.ECI:
                            int eci = ParseEci(bits);
                            if (eci == 26) encoding = new UTF8Encoding(false, true);
                            else if (eci == 3 || eci == 4) encoding = Encoding.Latin1;
                            else return null;
                            break;
                        case Mode.Names.NUMERIC:
                            if (!DecodeNumeric(bits, text, bits.readBits(mode.getCharacterCountBits(version)))) return null;
                            break;
                        case Mode.Names.ALPHANUMERIC:
                            if (!DecodeAlpha(bits, text, bits.readBits(mode.getCharacterCountBits(version)), fnc1)) return null;
                            break;
                        case Mode.Names.BYTE:
                            int count = bits.readBits(mode.getCharacterCountBits(version));
                            if (count < 0 || (count << 3) > bits.available()) return null;
                            var segment = new byte[count];
                            for (int i = 0; i < count; i++) segment[i] = (byte)bits.readBits(8);
                            segments.Add(segment);
                            text.Append(encoding.GetString(segment));
                            break;
                        default:
                            return null;
                    }
                }
            }
            catch (DecoderFallbackException) { return null; }
            catch (ArgumentException) { return null; }
        }

        private static bool DecodeNumeric(BitSource bits, StringBuilder text, int count)
        {
            while (count >= 3)
            {
                if (bits.available() < 10) return false;
                int v = bits.readBits(10);
                if (v >= 1000) return false;
                text.Append((char)('0' + v / 100)); text.Append((char)('0' + (v / 10) % 10));
                text.Append((char)('0' + v % 10)); count -= 3;
            }
            if (count == 2)
            {
                if (bits.available() < 7) return false;
                int v = bits.readBits(7); if (v >= 100) return false;
                text.Append((char)('0' + v / 10)); text.Append((char)('0' + v % 10));
            }
            else if (count == 1)
            {
                if (bits.available() < 4) return false;
                int v = bits.readBits(4); if (v >= 10) return false; text.Append((char)('0' + v));
            }
            return true;
        }

        private static bool DecodeAlpha(BitSource bits, StringBuilder text, int count, bool fnc1)
        {
            int start = text.Length;
            while (count >= 2)
            {
                if (bits.available() < 11) return false;
                int v = bits.readBits(11); if (v >= 2025) return false;
                text.Append(AlphaNumeric[v / 45]); text.Append(AlphaNumeric[v % 45]); count -= 2;
            }
            if (count == 1)
            {
                if (bits.available() < 6) return false;
                int v = bits.readBits(6); if (v >= 45) return false; text.Append(AlphaNumeric[v]);
            }
            if (fnc1)
            {
                for (int i = start; i < text.Length; i++)
                {
                    if (text[i] != '%') continue;
                    if (i + 1 < text.Length && text[i + 1] == '%') text.Remove(i + 1, 1); else text[i] = (char)0x1D;
                }
            }
            return true;
        }

        private static int ParseEci(BitSource bits)
        {
            int first = bits.readBits(8);
            if ((first & 0x80) == 0) return first;
            if ((first & 0xC0) == 0x80) return ((first & 0x3F) << 8) | bits.readBits(8);
            if ((first & 0xE0) == 0xC0) return ((first & 0x1F) << 16) | bits.readBits(16);
            throw new ArgumentException("Invalid ECI");
        }
    }

    internal sealed class QrParsedPayload
    {
        internal QrParsedPayload(string text, IReadOnlyList<byte[]> byteSegments) { Text = text; ByteSegments = byteSegments; }
        internal string Text { get; }
        internal IReadOnlyList<byte[]> ByteSegments { get; }
    }
}
