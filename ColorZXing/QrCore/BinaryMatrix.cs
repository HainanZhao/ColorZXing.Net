using System;
using ZXing.Common;

namespace ColorZXing.QrCore;

/// <summary>A tightly packed row-major binary image. Each byte is either 0 or 1.</summary>
public sealed class BinaryMatrix
{
    private readonly byte[] _bits;

    internal BinaryMatrix(int width, int height)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));
        Width = width;
        Height = height;
        _bits = new byte[checked(width * height)];
    }

    public int Width { get; }
    public int Height { get; }
    public ReadOnlyMemory<byte> Bytes => _bits;
    internal Span<byte> MutableBytes => _bits;

    public bool this[int x, int y]
    {
        get => Get(x, y);
        set
        {
            CheckCoordinates(x, y);
            _bits[y * Width + x] = value ? (byte)1 : (byte)0;
        }
    }

    public bool Get(int x, int y)
    {
        CheckCoordinates(x, y);
        return _bits[y * Width + x] != 0;
    }

    public void CopyTo(Span<byte> destination)
    {
        if (destination.Length < _bits.Length)
            throw new ArgumentException("The destination is too small.", nameof(destination));
        _bits.AsSpan().CopyTo(destination);
    }

    /// <summary>Creates the ZXing.Net matrix used by the existing detector.</summary>
    public BitMatrix ToBitMatrix()
    {
        var result = new BitMatrix(Width, Height);
        for (var y = 0; y < Height; y++)
        {
            var row = y * Width;
            for (var x = 0; x < Width; x++)
                if (_bits[row + x] != 0)
                    result[x, y] = true;
        }
        return result;
    }

    public BitMatrix ToZXingBitMatrix() => ToBitMatrix();

    private void CheckCoordinates(int x, int y)
    {
        if ((uint)x >= (uint)Width)
            throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(y));
    }
}
