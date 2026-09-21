using System;
using System.Collections.Generic;

namespace ColorZXing.QrCore
{
    /// <summary>The payload recovered from an already sampled QR Model 2 symbol.</summary>
    internal sealed class QrDecodedResult
    {
        internal QrDecodedResult(string text, IReadOnlyList<byte[]> byteSegments,
            byte[] rawBytes, int version, string errorCorrectionLevel,
            int errorsCorrected, bool mirrored, int mask)
        {
            Text = text;
            ByteSegments = byteSegments;
            RawBytes = rawBytes;
            Version = version;
            ErrorCorrectionLevel = errorCorrectionLevel;
            ErrorsCorrected = errorsCorrected;
            IsMirrored = mirrored;
            Mask = mask;
        }

        internal string Text { get; }
        internal IReadOnlyList<byte[]> ByteSegments { get; }
        internal byte[] RawBytes { get; }
        internal int Version { get; }
        internal string ErrorCorrectionLevel { get; }
        internal int ErrorsCorrected { get; }
        internal bool IsMirrored { get; }
        internal int Mask { get; }
    }
}
