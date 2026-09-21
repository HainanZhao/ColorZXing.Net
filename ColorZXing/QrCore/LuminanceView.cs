using System;

namespace ColorZXing.QrCore;

/// <summary>
/// A non-owning, strided view over an 8-bit grayscale or interleaved RGB image.
/// The source memory is retained by the caller; this type does not copy it.
/// </summary>
public readonly struct LuminanceView
{
    private readonly ReadOnlyMemory<byte> _source;

    public LuminanceView(ReadOnlyMemory<byte> source, int width, int height, int rowStride,
        QrPixelFormat format)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));
        var bytesPerPixel = GetBytesPerPixel(format);
        if (rowStride < checked(width * bytesPerPixel))
            throw new ArgumentOutOfRangeException(nameof(rowStride), "The stride is smaller than one image row.");
        var required = checked((height - 1) * rowStride + width * bytesPerPixel);
        if (source.Length < required)
            throw new ArgumentException("The source memory is too small for the image and stride.", nameof(source));

        _source = source;
        Width = width;
        Height = height;
        RowStride = rowStride;
        Format = format;
    }

    public int Width { get; }
    public int Height { get; }
    public int RowStride { get; }
    public QrPixelFormat Format { get; }
    public int BytesPerPixel => GetBytesPerPixel(Format);
    public bool IsContiguous => RowStride == checked(Width * BytesPerPixel);
    public ReadOnlyMemory<byte> Source => _source;

    public static LuminanceView FromGray8(ReadOnlyMemory<byte> pixels, int width, int height, int rowStride)
        => new(pixels, width, height, rowStride, QrPixelFormat.Gray8);

    public static LuminanceView FromGray8(ReadOnlyMemory<byte> pixels, int width, int height)
        => FromGray8(pixels, width, height, width);

    public static LuminanceView FromRgb(ReadOnlyMemory<byte> pixels, int width, int height, int rowStride)
        => new(pixels, width, height, rowStride, QrPixelFormat.Rgb24);

    public static LuminanceView FromRgb(ReadOnlyMemory<byte> pixels, int width, int height)
        => FromRgb(pixels, width, height, checked(width * 3));

    public static LuminanceView FromRgba(ReadOnlyMemory<byte> pixels, int width, int height, int rowStride)
        => new(pixels, width, height, rowStride, QrPixelFormat.Rgba32);

    public static LuminanceView FromRgba(ReadOnlyMemory<byte> pixels, int width, int height)
        => FromRgba(pixels, width, height, checked(width * 4));

    public static LuminanceView FromBgra(ReadOnlyMemory<byte> pixels, int width, int height, int rowStride)
        => new(pixels, width, height, rowStride, QrPixelFormat.Bgra32);

    public static LuminanceView FromBgra(ReadOnlyMemory<byte> pixels, int width, int height)
        => FromBgra(pixels, width, height, checked(width * 4));

    public byte GetPixel(int x, int y)
    {
        if ((uint)x >= (uint)Width)
            throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(y));
        return LuminanceAt(_source.Span.Slice(y * RowStride), x, Format);
    }

    /// <summary>Copies the view into tightly packed luminance bytes.</summary>
    public void CopyTo(Span<byte> destination)
    {
        if (destination.Length < checked(Width * Height))
            throw new ArgumentException("The destination is too small.", nameof(destination));

        var source = _source.Span;
        var target = destination;
        if (Format == QrPixelFormat.Gray8)
        {
            for (var y = 0; y < Height; y++)
                source.Slice(y * RowStride, Width).CopyTo(target.Slice(y * Width, Width));
            return;
        }

        for (var y = 0; y < Height; y++)
        {
            var row = source.Slice(y * RowStride);
            var output = target.Slice(y * Width, Width);
            for (var x = 0; x < Width; x++)
                output[x] = LuminanceAt(row, x, Format);
        }
    }

    public byte[] ToArray()
    {
        var result = new byte[checked(Width * Height)];
        CopyTo(result);
        return result;
    }

    internal ReadOnlySpan<byte> Row(int y) => _source.Span.Slice(y * RowStride);

    internal static int GetBytesPerPixel(QrPixelFormat format) => format switch
    {
        QrPixelFormat.Gray8 => 1,
        QrPixelFormat.Rgb24 => 3,
        QrPixelFormat.Rgba32 or QrPixelFormat.Bgra32 => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(format))
    };

    internal static byte LuminanceAt(ReadOnlySpan<byte> row, int x, QrPixelFormat format)
    {
        var p = x * GetBytesPerPixel(format);
        if (format == QrPixelFormat.Gray8)
            return row[p];

        var r = format == QrPixelFormat.Bgra32 ? row[p + 2] : row[p];
        var g = row[p + 1];
        var b = format == QrPixelFormat.Bgra32 ? row[p] : row[p + 2];
        // Integer Rec.601 coefficients, matching the luminance convention used by ZXing.
        return (byte)((306 * r + 601 * g + 117 * b + 512) >> 10);
    }
}
