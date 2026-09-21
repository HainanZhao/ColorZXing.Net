using System;
using ZXing;

namespace ColorZXing.QrCore;

/// <summary>Lazy ZXing.Net adapter for callers that still need a LuminanceSource.</summary>
public sealed class LuminanceViewSource : LuminanceSource
{
    private readonly LuminanceView _view;
    private byte[] _matrix;

    public LuminanceViewSource(in LuminanceView view) : base(view.Width, view.Height) => _view = view;

    public override byte[] Matrix
    {
        get
        {
            if (_matrix == null)
            {
                var result = new byte[checked(Width * Height)];
                _view.CopyTo(result);
                _matrix = result;
            }
            return _matrix;
        }
    }

    public override byte[] getRow(int y, byte[] row)
    {
        if ((uint)y >= (uint)Height)
            throw new ArgumentOutOfRangeException(nameof(y));
        if (row == null || row.Length < Width)
            row = new byte[Width];
        var source = _view.Row(y);
        if (_view.Format == QrPixelFormat.Gray8)
            source.Slice(0, Width).CopyTo(row.AsSpan());
        else
            for (var x = 0; x < Width; x++)
                row[x] = LuminanceView.LuminanceAt(source, x, _view.Format);
        return row;
    }
}
