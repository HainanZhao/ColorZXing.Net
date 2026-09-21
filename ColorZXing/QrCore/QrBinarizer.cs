using System;
using System.Numerics;

namespace ColorZXing.QrCore;

/// <summary>
/// Fast local QR thresholding based on zxing-cpp 3.1.1's newer hybrid algorithm.
/// </summary>
// Algorithm structure adapted from zxing-cpp/core/src/HybridBinarizer.cpp (v3.1.1),
// Copyright 2016 Nu-book Inc. and ZXing authors, SPDX-License-Identifier: Apache-2.0.
public static unsafe class QrBinarizer
{
    private const int BlockSize = 8;
    private const int WindowSize = 40;
    private const int MinimumDynamicRange = 24;

    public static BinaryMatrix Binarize(in LuminanceView image)
    {
        if (image.Format == QrPixelFormat.Gray8)
            return BinarizeGray(image);
        if (image.Width < WindowSize || image.Height < WindowSize)
            return GlobalThreshold(image);

        var subWidth = (image.Width + BlockSize - 1) / BlockSize;
        var subHeight = (image.Height + BlockSize - 1) / BlockSize;
        var thresholds = new byte[checked(subWidth * subHeight)];
        var anyThreshold = false;

        for (var by = 0; by < subHeight; by++)
        {
            var y0 = Math.Min(by * BlockSize, image.Height - BlockSize);
            for (var bx = 0; bx < subWidth; bx++)
            {
                var x0 = Math.Min(bx * BlockSize, image.Width - BlockSize);
                var min = 255;
                var max = 0;
                for (var y = y0; y < y0 + BlockSize; y++)
                {
                    var row = image.Row(y);
                    for (var x = x0; x < x0 + BlockSize; x++)
                    {
                        var value = LuminanceView.LuminanceAt(row, x, image.Format);
                        if (value < min) min = value;
                        if (value > max) max = value;
                    }
                }

                var threshold = max - min > MinimumDynamicRange ? (byte)((max + min) / 2) : (byte)0;
                thresholds[by * subWidth + bx] = threshold;
                anyThreshold |= threshold != 0;
            }
        }

        if (!anyThreshold)
            return GlobalThreshold(image);

        SmoothAndFill(thresholds, subWidth, subHeight);
        var matrix = new BinaryMatrix(image.Width, image.Height);
        for (var by = 0; by < subHeight; by++)
        {
            var y0 = Math.Min(by * BlockSize, image.Height - BlockSize);
            for (var bx = 0; bx < subWidth; bx++)
            {
                var x0 = Math.Min(bx * BlockSize, image.Width - BlockSize);
                var threshold = thresholds[by * subWidth + bx];
                for (var y = y0; y < y0 + BlockSize && y < image.Height; y++)
                {
                    var output = matrix.MutableBytes.Slice(y * image.Width + x0);
                    var row = image.Row(y);
                    var count = Math.Min(BlockSize, image.Width - x0);
                    if (image.Format == QrPixelFormat.Gray8)
                        ThresholdGray(row.Slice(x0, count), output.Slice(0, count), threshold);
                    else
                        for (var x = 0; x < count; x++)
                            output[x] = LuminanceView.LuminanceAt(row, x0 + x, image.Format) <= threshold ? (byte)1 : (byte)0;
                }
            }
        }
        return matrix;
    }

    private static BinaryMatrix BinarizeGray(in LuminanceView image)
    {
        if (image.Width < WindowSize || image.Height < WindowSize)
            return GlobalThreshold(image);

        var subWidth = (image.Width + BlockSize - 1) / BlockSize;
        var subHeight = (image.Height + BlockSize - 1) / BlockSize;
        var thresholds = new byte[checked(subWidth * subHeight)];
        var source = image.Source.Span;
        var anyThreshold = false;
        for (var by = 0; by < subHeight; by++)
        {
            var y0 = Math.Min(by * BlockSize, image.Height - BlockSize);
            for (var bx = 0; bx < subWidth; bx++)
            {
                var x0 = Math.Min(bx * BlockSize, image.Width - BlockSize);
                var min = 255;
                var max = 0;
                for (var y = y0; y < y0 + BlockSize; y++)
                {
                    var row = source.Slice(y * image.RowStride + x0);
                    for (var x = 0; x < BlockSize; x++)
                    {
                        var value = row[x];
                        if (value < min) min = value;
                        if (value > max) max = value;
                    }
                    // Once the full byte range is observed, no later sample can
                    // change this block's threshold. QR rasters commonly hit this
                    // path in the first one or two rows.
                    if (min == 0 && max == 255)
                        break;
                }
                var threshold = max - min > MinimumDynamicRange ? (byte)((max + min) / 2) : (byte)0;
                thresholds[by * subWidth + bx] = threshold;
                anyThreshold |= threshold != 0;
            }
        }
        if (!anyThreshold)
            return GlobalThreshold(image);
        SmoothAndFill(thresholds, subWidth, subHeight);

        var matrix = new BinaryMatrix(image.Width, image.Height);
        fixed (byte* sourcePtr = source)
        fixed (byte* destinationPtr = matrix.MutableBytes)
        {
            for (var by = 0; by < subHeight; by++)
            {
                var y0 = Math.Min(by * BlockSize, image.Height - BlockSize);
                for (var bx = 0; bx < subWidth; bx++)
                {
                    var x0 = Math.Min(bx * BlockSize, image.Width - BlockSize);
                    var threshold = thresholds[by * subWidth + bx];
                    var count = Math.Min(BlockSize, image.Width - x0);
                    for (var y = y0; y < y0 + BlockSize && y < image.Height; y++)
                        ThresholdGray(sourcePtr + y * image.RowStride + x0,
                            destinationPtr + y * image.Width + x0, count, threshold);
                }
            }
        }
        return matrix;
    }

    private static void ThresholdGray(byte* source, byte* destination, int length, byte threshold)
    {
        for (var i = 0; i < length; i++)
            destination[i] = source[i] <= threshold ? (byte)1 : (byte)0;
    }

    public static ZXing.Common.BitMatrix BinarizeToBitMatrix(in LuminanceView image)
        => Binarize(image).ToBitMatrix();

    private static void ThresholdGray(ReadOnlySpan<byte> source, Span<byte> destination, byte threshold)
    {
        var width = Vector<byte>.Count;
        var thresholdVector = new Vector<byte>(threshold);
        var one = new Vector<byte>(1);
        var i = 0;
        for (; i + width <= source.Length; i += width)
        {
            var values = new Vector<byte>(source.Slice(i, width));
            Vector.BitwiseAnd(Vector.LessThanOrEqual(values, thresholdVector), one).CopyTo(destination.Slice(i, width));
        }
        for (; i < source.Length; i++)
            destination[i] = source[i] <= threshold ? (byte)1 : (byte)0;
    }

    private static void SmoothAndFill(byte[] thresholds, int width, int height)
    {
        var smoothed = new byte[thresholds.Length];
        const int radius = 2;
        // Prefix sums preserve the exact 5x5 non-zero average while reducing
        // the 25-neighbor smoothing pass to constant work per block.
        var prefixSum = new int[checked((width + 1) * (height + 1))];
        var prefixCount = new int[prefixSum.Length];
        for (var y = 0; y < height; y++)
        {
            var rowSum = 0;
            var rowCount = 0;
            for (var x = 0; x < width; x++)
            {
                var value = thresholds[y * width + x];
                rowSum += value;
                rowCount += value > 0 ? 1 : 0;
                var p = (y + 1) * (width + 1) + x + 1;
                prefixSum[p] = prefixSum[p - (width + 1)] + rowSum;
                prefixCount[p] = prefixCount[p - (width + 1)] + rowCount;
            }
        }
        for (var y = 0; y < height; y++)
        {
            var top = Math.Clamp(y, radius, height - radius - 1);
            for (var x = 0; x < width; x++)
            {
                var left = Math.Clamp(x, radius, width - radius - 1);
                var center = thresholds[y * width + x] * 2;
                var sum = center;
                var count = center > 0 ? 2 : 0;
                var x0 = left - radius;
                var x1 = left + radius + 1;
                var y0 = top - radius;
                var y1 = top + radius + 1;
                var p00 = y0 * (width + 1) + x0;
                var p01 = y0 * (width + 1) + x1;
                var p10 = y1 * (width + 1) + x0;
                var p11 = y1 * (width + 1) + x1;
                sum += prefixSum[p11] - prefixSum[p01] - prefixSum[p10] + prefixSum[p00];
                count += prefixCount[p11] - prefixCount[p01] - prefixCount[p10] + prefixCount[p00];
                smoothed[y * width + x] = count > 0 ? (byte)(sum / count) : (byte)0;
            }
        }

        // zxing-cpp intentionally fills gaps in row-major order. This keeps huge
        // no-contrast regions deterministic and avoids a second nearest-neighbor pass.
        var last = -1;
        for (var i = 0; i < smoothed.Length; i++)
        {
            if (smoothed[i] == 0) continue;
            if (last >= 0)
                Array.Fill(smoothed, smoothed[last], last + 1, i - last - 1);
            last = i;
        }
        if (last < 0)
            return;
        Array.Fill(smoothed, smoothed[last], last + 1, smoothed.Length - last - 1);
        Array.Copy(smoothed, thresholds, smoothed.Length);
    }

    private static BinaryMatrix GlobalThreshold(in LuminanceView image)
    {
        Span<int> histogram = stackalloc int[256];
        var source = image.Source.Span;
        for (var y = 0; y < image.Height; y++)
        {
            var row = source.Slice(y * image.RowStride);
            for (var x = 0; x < image.Width; x++)
                histogram[LuminanceView.LuminanceAt(row, x, image.Format)]++;
        }

        long total = 0;
        for (var i = 0; i < histogram.Length; i++) total += (long)i * histogram[i];
        var best = 0;
        long backgroundSum = 0;
        var backgroundCount = 0;
        var bestVariance = -1d;
        for (var threshold = 0; threshold < histogram.Length; threshold++)
        {
            backgroundCount += histogram[threshold];
            if (backgroundCount == 0) continue;
            var foregroundCount = image.Width * image.Height - backgroundCount;
            if (foregroundCount == 0) break;
            backgroundSum += (long)threshold * histogram[threshold];
            var difference = (double)backgroundSum * foregroundCount - (double)(total - backgroundSum) * backgroundCount;
            var variance = difference * difference;
            if (variance > bestVariance)
            {
                bestVariance = variance;
                best = threshold;
            }
        }

        var result = new BinaryMatrix(image.Width, image.Height);
        for (var y = 0; y < image.Height; y++)
        {
            var row = image.Source.Span.Slice(y * image.RowStride);
            var output = result.MutableBytes.Slice(y * image.Width, image.Width);
            if (image.Format == QrPixelFormat.Gray8)
                ThresholdGray(row.Slice(0, image.Width), output, (byte)best);
            else
                for (var x = 0; x < image.Width; x++)
                    output[x] = LuminanceView.LuminanceAt(row, x, image.Format) <= best ? (byte)1 : (byte)0;
        }
        return result;
    }
}
