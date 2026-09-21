using ColorZXing.QrCore;
using NUnit.Framework;
using System;
using System.Linq;
using ZXing;
using ZXing.Common;

namespace NUnitTest;

[TestFixture]
public sealed class QrCoreImageTests
{
    [Test]
    public void Gray8ViewHonorsPaddingAndOddDimensions()
    {
        const int width = 43;
        const int height = 41;
        const int stride = 48;
        var pixels = new byte[stride * height];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                pixels[y * stride + x] = (byte)((x * 7 + y * 11) & 255);
        for (var i = width; i < stride; i++)
            for (var y = 0; y < height; y++)
                pixels[y * stride + i] = 255;

        var view = LuminanceView.FromGray8(pixels, width, height, stride);
        Assert.That(view.GetPixel(42, 40), Is.EqualTo((byte)((42 * 7 + 40 * 11) & 255)));
        var binary = QrBinarizer.Binarize(view);
        Assert.That(binary.Width, Is.EqualTo(width));
        Assert.That(binary.Height, Is.EqualTo(height));
        Assert.That(binary.Bytes.Length, Is.EqualTo(width * height));
        Assert.That(binary.Bytes.ToArray().All(v => v is 0 or 1), Is.True);
    }

    [Test]
    public void RgbLayoutsProduceTheSameLuminance()
    {
        var rgb = new byte[] { 20, 100, 200, 240, 30, 10, 2, 3, 4 };
        var rgba = new byte[] { 20, 100, 200, 7, 240, 30, 10, 8, 2, 3, 4, 9 };
        var bgra = new byte[] { 200, 100, 20, 7, 10, 30, 240, 8, 4, 3, 2, 9 };
        var a = LuminanceView.FromRgb(rgb, 3, 1);
        var b = LuminanceView.FromRgba(rgba, 3, 1);
        var c = LuminanceView.FromBgra(bgra, 3, 1);
        Assert.That(b.ToArray(), Is.EqualTo(a.ToArray()));
        Assert.That(c.ToArray(), Is.EqualTo(a.ToArray()));
    }

    [Test]
    public void LowContrastAndGradientAreStable()
    {
        const int width = 64;
        const int height = 48;
        var pixels = new byte[width * height];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                pixels[y * width + x] = (byte)(x < width / 2 ? 90 : 165);
        var matrix = QrBinarizer.Binarize(LuminanceView.FromGray8(pixels, width, height));
        Assert.That(matrix[0, height / 2], Is.True);
        Assert.That(matrix[width - 1, height / 2], Is.False);

        var lowContrast = new byte[width * height];
        Array.Fill(lowContrast, (byte)120);
        Assert.DoesNotThrow(() => QrBinarizer.Binarize(LuminanceView.FromGray8(lowContrast, width, height)));
    }

    [Test]
    public void BinaryMatrixAdaptsToZxingBitMatrix()
    {
        var pixels = new byte[] { 0, 255, 0, 255, 0, 255 };
        var binary = QrBinarizer.Binarize(LuminanceView.FromGray8(pixels, 3, 2));
        BitMatrix matrix = binary.ToBitMatrix();
        Assert.That(matrix.Width, Is.EqualTo(3));
        Assert.That(matrix.Height, Is.EqualTo(2));
        Assert.That(matrix[0, 0], Is.True);
        Assert.That(matrix[1, 0], Is.False);
        Assert.That(matrix[2, 1], Is.False);
    }

    [Test]
    public void HighContrastDifferentialMatchesZxingHybrid()
    {
        const int width = 64;
        const int height = 48;
        var pixels = new byte[width * height];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                pixels[y * width + x] = (byte)(((x / 4 + y / 4) & 1) == 0 ? 0 : 255);

        var view = LuminanceView.FromGray8(pixels, width, height);
        var actual = QrBinarizer.Binarize(view).ToBitMatrix();
        var expected = new BinaryBitmap(new HybridBinarizer(new LuminanceViewSource(view))).BlackMatrix;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                Assert.That(actual[x, y], Is.EqualTo(expected[x, y]), $"pixel ({x},{y})");
    }

    [Test]
    public void LuminanceSourceRowAdapterDoesNotReadPadding()
    {
        var pixels = new byte[] { 10, 20, 30, 99, 40, 50, 60, 99 };
        var view = LuminanceView.FromGray8(pixels, 3, 2, 4);
        var source = new LuminanceViewSource(view);
        Assert.That(source.getRow(1, null), Is.EqualTo(new byte[] { 40, 50, 60 }));
    }
}
