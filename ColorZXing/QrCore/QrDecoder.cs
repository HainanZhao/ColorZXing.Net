using System;
using System.Buffers;
using ZXing.Common;

namespace ColorZXing.QrCore
{
    /// <summary>Decodes a QR Model 2 module matrix after sampling.</summary>
    internal static class QrDecoder
    {
        private static readonly ReedSolomonDecoder Rs = new ReedSolomonDecoder(GenericGF.QR_CODE_FIELD_256);

        internal static QrDecodedResult Decode(BitMatrix modules)
        {
            if (modules == null) throw new ArgumentNullException(nameof(modules));
            if (modules.Width != modules.Height) return null;
            // The parser temporarily unmasks the matrix. It is restored before returning,
            // which avoids copying every sampled symbol on the common (non-mirrored) path.
            var parser = BitMatrixParser.createBitMatrixParser(modules);
            if (parser == null) return null;
            var first = TryDecode(parser, false);
            if (first != null) return first;

            // A mirrored QR is transposed. The parser's mirror operation is deliberately
            // done only after the ordinary attempt has failed. The matrix is restored on
            // success and on all normal failures; callers can therefore reuse it.
            parser.setMirror(true);
            if (parser.readVersion() == null || parser.readFormatInformation() == null) return null;
            parser.mirror();
            var result = TryDecode(parser, true);
            parser.mirror(); // leave the caller's matrix in its original orientation
            return result;
        }

        internal static QrDecodedResult Decode(bool[][] modules)
        {
            if (modules == null || modules.Length == 0) throw new ArgumentNullException(nameof(modules));
            int dimension = modules.Length;
            var matrix = new BitMatrix(dimension);
            for (int y = 0; y < dimension; y++)
            {
                if (modules[y] == null || modules[y].Length != dimension) throw new ArgumentException("QR matrix must be square", nameof(modules));
                for (int x = 0; x < dimension; x++) if (modules[y][x]) matrix[x, y] = true;
            }
            return Decode(matrix);
        }

        /// <summary>Decodes a row-major byte matrix (zero is white, nonzero is black).</summary>
        internal static QrDecodedResult Decode(ReadOnlySpan<byte> modules, int dimension)
        {
            if (dimension < 1 || modules.Length != dimension * dimension) throw new ArgumentException("Invalid QR matrix", nameof(modules));
            var matrix = new BitMatrix(dimension);
            for (int y = 0, offset = 0; y < dimension; y++)
                for (int x = 0; x < dimension; x++, offset++) if (modules[offset] != 0) matrix[x, y] = true;
            return Decode(matrix);
        }

        private static QrDecodedResult TryDecode(BitMatrixParser parser, bool mirrored)
        {
            var version = parser.readVersion();
            var format = parser.readFormatInformation();
            if (version == null || format == null) return null;
            var codewords = parser.readCodewords();
            // readCodewords unmasks in-place. Restore immediately; decoding below only
            // touches the extracted byte array and this keeps the API side-effect free.
            parser.remask();
            if (codewords == null) return null;
            DataBlock[] blocks;
            try { blocks = DataBlock.getDataBlocks(codewords, version, format.ErrorCorrectionLevel); }
            catch (ArgumentException) { return null; }
            int totalData = 0;
            for (int i = 0; i < blocks.Length; i++) totalData += blocks[i].NumDataCodewords;
            var data = new byte[totalData];
            int dataOffset = 0;
            int errors = 0;
            for (int i = 0; i < blocks.Length; i++)
            {
                var bytes = blocks[i].Codewords;
                int[] values = ArrayPool<int>.Shared.Rent(bytes.Length);
                try
                {
                    for (int j = 0; j < bytes.Length; j++) values[j] = bytes[j] & 0xff;
                    int corrected;
                    if (!Rs.decodeWithECCount(values, bytes.Length - blocks[i].NumDataCodewords, out corrected)) return null;
                    errors += corrected;
                    for (int j = 0; j < blocks[i].NumDataCodewords; j++) data[dataOffset++] = (byte)values[j];
                }
                finally { ArrayPool<int>.Shared.Return(values, clearArray: false); }
            }
            var payload = DecodedBitStreamParser.Decode(data, version, format.ErrorCorrectionLevel);
            if (payload == null) return null;
            return new QrDecodedResult(payload.Text, payload.ByteSegments, data, version.VersionNumber,
                format.ErrorCorrectionLevel.Name, errors, mirrored, format.DataMask);
        }

    }
}
