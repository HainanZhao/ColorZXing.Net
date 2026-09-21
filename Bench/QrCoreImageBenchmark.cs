using System.Diagnostics;
using ColorZXing.QrCore;
using ZXing;
using ZXing.Common;

namespace Bench;

internal static class QrCoreImageBenchmark
{
    internal static void Run(byte[] gray, int width, int height, int iterations)
    {
        var view = LuminanceView.FromGray8(gray, width, height);
        // Warm both paths so the report measures steady-state preprocessing.
        _ = QrBinarizer.Binarize(view);
        _ = new BinaryBitmap(new HybridBinarizer(new LuminanceViewSource(view))).BlackMatrix;

        var coreStart = Stopwatch.StartNew();
        for (var i = 0; i < iterations; i++)
            _ = QrBinarizer.Binarize(view);
        coreStart.Stop();

        var zxingStart = Stopwatch.StartNew();
        for (var i = 0; i < iterations; i++)
            _ = new BinaryBitmap(new HybridBinarizer(new LuminanceViewSource(view))).BlackMatrix;
        zxingStart.Stop();

        Console.WriteLine($"QrCore 8x8 threshold {width}x{height}: {coreStart.Elapsed.TotalMilliseconds / iterations:F3} ms/op");
        Console.WriteLine($"ZXing.Net HybridBinarizer {width}x{height}: {zxingStart.Elapsed.TotalMilliseconds / iterations:F3} ms/op");
    }
}
