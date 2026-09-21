using System;
using ZXing.Common;

namespace ColorZXing.QrCore
{
    /// <summary>Stable internal entry point for sampled-module decoding.</summary>
    internal static class QrCoreDecoder
    {
        internal static QrDecodedResult Decode(BitMatrix modules) => QrDecoder.Decode(modules);
        internal static QrDecodedResult Decode(bool[][] modules) => QrDecoder.Decode(modules);
        internal static QrDecodedResult Decode(ReadOnlySpan<byte> modules, int dimension) => QrDecoder.Decode(modules, dimension);
    }
}
