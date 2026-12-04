using SkiaSharp;

namespace Whyland.Infrastructure.Storage;

/// <summary>Reduces an image to a limited palette, with optional Floyd–Steinberg dithering.</summary>
internal static class ImageQuantizer
{
    #region Fields
    /// <summary>Bits per channel kept in the nearest-colour cache key (5 bits = 32768 buckets).</summary>
    private const int BucketBits = 5;

    private const int BucketSide = 1 << BucketBits;
    private const int BucketCount = BucketSide * BucketSide * BucketSide;

    /// <summary>Only every third pixel feeds the palette, which is plenty for a colour histogram.</summary>
    private const int HistogramSampleStep = 3;
    #endregion

    /// <summary>Quantizes a bitmap to at most <paramref name="maxColors"/> colours.</summary>
    /// <param name="source">The image to reduce.</param>
    /// <param name="maxColors">Palette size; the previous pipeline used 256 down to 16.</param>
    /// <param name="dither">Whether to diffuse quantization error with Floyd–Steinberg.</param>
    /// <returns>A new bitmap; the caller owns it.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the operation is not valid in the current state.</exception>
    public static SKBitmap Quantize(SKBitmap source, int maxColors, bool dither)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxColors, 2);

        var pixels = source.Pixels;
        var palette = BuildPalette(pixels, maxColors);

        if (palette.Length == 0)
            throw new InvalidOperationException("The image has no pixels to quantize.");

        var width = source.Width;
        var height = source.Height;
        var lookup = new int[BucketCount];
        Array.Fill(lookup, -1);

        var result = new SKColor[pixels.Length];

        // Two float rows of per-channel error: the one being consumed and the one being filled for
        // the next scanline. The +2 columns keep the 7/16 neighbour inside the buffer.
        var currentRow = dither ? new float[(width + 2) * 3] : [];
        var nextRow = dither ? new float[(width + 2) * 3] : [];

        for (var y = 0; y < height; y++)
        {
            if (dither)
            {
                (currentRow, nextRow) = (nextRow, currentRow);
                Array.Clear(nextRow);
            }

            for (var x = 0; x < width; x++)
            {
                var index = (y * width) + x;
                var pixel = pixels[index];
                var offset = (x + 1) * 3;

                var red = pixel.Red + (dither ? currentRow[offset] : 0f);
                var green = pixel.Green + (dither ? currentRow[offset + 1] : 0f);
                var blue = pixel.Blue + (dither ? currentRow[offset + 2] : 0f);

                red = Math.Clamp(red, 0f, 255f);
                green = Math.Clamp(green, 0f, 255f);
                blue = Math.Clamp(blue, 0f, 255f);

                var paletteIndex = NearestIndex(
                    palette,
                    lookup,
                    (int)MathF.Round(red),
                    (int)MathF.Round(green),
                    (int)MathF.Round(blue));

                var chosen = palette[paletteIndex];

                // Alpha is carried over from the source pixel: quantizing the colour must not flatten
                // a transparent logo into a black square.
                result[index] = new SKColor(chosen.Red, chosen.Green, chosen.Blue, pixel.Alpha);

                if (!dither)
                    continue;

                var errorRed = red - chosen.Red;
                var errorGreen = green - chosen.Green;
                var errorBlue = blue - chosen.Blue;

                currentRow[offset + 3] += errorRed * 7 / 16f;
                nextRow[offset - 3] += errorRed * 3 / 16f;
                nextRow[offset] += errorRed * 5 / 16f;
                nextRow[offset + 3] += errorRed / 16f;

                currentRow[offset + 4] += errorGreen * 7 / 16f;
                nextRow[offset - 2] += errorGreen * 3 / 16f;
                nextRow[offset + 1] += errorGreen * 5 / 16f;
                nextRow[offset + 4] += errorGreen / 16f;

                currentRow[offset + 5] += errorBlue * 7 / 16f;
                nextRow[offset - 1] += errorBlue * 3 / 16f;
                nextRow[offset + 2] += errorBlue * 5 / 16f;
                nextRow[offset + 5] += errorBlue / 16f;
            }
        }

        var quantized = new SKBitmap(new SKImageInfo(width, height, source.ColorType, source.AlphaType))
        {
            Pixels = result,
        };

        return quantized;
    }

    #region Helpers
    /// <summary>Finds the closest palette colour, memoizing the answer per 5-bit colour bucket so a multi-megapixel image does not run millions of full palette scans.</summary>
    /// <param name="palette">The palette.</param>
    /// <param name="lookup">The lookup.</param>
    /// <param name="red">The red.</param>
    /// <param name="green">The green.</param>
    /// <param name="blue">The blue.</param>
    /// <returns>The index of the closest palette colour.</returns>
    private static int NearestIndex(SKColor[] palette, int[] lookup, int red, int green, int blue)
    {
        var shift = 8 - BucketBits;
        var key = ((red >> shift) << (BucketBits * 2)) | ((green >> shift) << BucketBits) | (blue >> shift);

        var cached = lookup[key];
        if (cached >= 0)
            return cached;

        var bestIndex = 0;
        var bestDistance = int.MaxValue;

        for (var i = 0; i < palette.Length; i++)
        {
            var deltaRed = red - palette[i].Red;
            var deltaGreen = green - palette[i].Green;
            var deltaBlue = blue - palette[i].Blue;
            var distance = (deltaRed * deltaRed) + (deltaGreen * deltaGreen) + (deltaBlue * deltaBlue);

            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            bestIndex = i;

            if (distance == 0)
                break;
        }

        lookup[key] = bestIndex;

        return bestIndex;
    }

    /// <summary>Builds at most <paramref name="maxColors"/> representative colours with median cut: repeatedly split the box with the widest channel at its weighted median.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="maxColors">The max colors.</param>
    /// <returns>At most the requested number of representative colours.</returns>
    private static SKColor[] BuildPalette(SKColor[] pixels, int maxColors)
    {
        var histogram = new Dictionary<uint, int>();

        for (var i = 0; i < pixels.Length; i += HistogramSampleStep)
        {
            var pixel = pixels[i];
            var key = ((uint)pixel.Red << 16) | ((uint)pixel.Green << 8) | pixel.Blue;

            histogram[key] = histogram.TryGetValue(key, out var count) ? count + 1 : 1;
        }

        var entries = new ColorCount[histogram.Count];
        var entryIndex = 0;

        foreach (var pair in histogram)
            entries[entryIndex++] = new ColorCount(pair.Key, pair.Value);

        if (entries.Length <= maxColors)
            return entries.Select(entry => ToColor(entry.Key)).ToArray();

        var boxes = new List<(int Start, int Length)> { (0, entries.Length) };

        while (boxes.Count < maxColors)
        {
            var widestBox = -1;
            var widestChannel = 0;
            var widestRange = 0;

            for (var boxIndex = 0; boxIndex < boxes.Count; boxIndex++)
            {
                var (start, length) = boxes[boxIndex];

                if (length < 2)
                    continue;

                var range = GetChannels(entries, start, length, out var channel);

                if (range <= widestRange)
                    continue;

                widestRange = range;
                widestChannel = channel;
                widestBox = boxIndex;
            }

            if (widestBox < 0)
                break;

            var (boxStart, boxLength) = boxes[widestBox];

            Array.Sort(
                entries,
                boxStart,
                boxLength,
                Comparer<ColorCount>.Create(
                    (left, right) => GetChannel(left.Key, widestChannel).CompareTo(GetChannel(right.Key, widestChannel))));

            long total = 0;

            for (var i = boxStart; i < boxStart + boxLength; i++)
                total += entries[i].Count;

            long accumulated = 0;
            var split = boxStart;

            while (split < boxStart + boxLength - 1 && accumulated * 2 < total)
            {
                accumulated += entries[split].Count;
                split++;
            }

            if (split <= boxStart)
                split = boxStart + 1;

            boxes[widestBox] = (boxStart, split - boxStart);
            boxes.Add((split, boxStart + boxLength - split));
        }

        return boxes.Select(box => AverageColor(entries, box.Start, box.Length)).ToArray();
    }

    /// <summary>Returns the widest channel range of one box and names that channel in <paramref name="channel"/>.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="start">The start.</param>
    /// <param name="length">The maximum length.</param>
    /// <param name="channel">The channel.</param>
    /// <returns>The widest channel range, with the channel named in the out parameter.</returns>
    private static int GetChannels(ColorCount[] entries, int start, int length, out int channel)
    {
        int minRed = 255, maxRed = 0;
        int minGreen = 255, maxGreen = 0;
        int minBlue = 255, maxBlue = 0;

        for (var i = start; i < start + length; i++)
        {
            var key = entries[i].Key;
            var red = GetChannel(key, 0);
            var green = GetChannel(key, 1);
            var blue = GetChannel(key, 2);

            minRed = Math.Min(minRed, red);
            maxRed = Math.Max(maxRed, red);
            minGreen = Math.Min(minGreen, green);
            maxGreen = Math.Max(maxGreen, green);
            minBlue = Math.Min(minBlue, blue);
            maxBlue = Math.Max(maxBlue, blue);
        }

        channel = 0;
        var widest = maxRed - minRed;

        if (maxGreen - minGreen > widest)
        {
            widest = maxGreen - minGreen;
            channel = 1;
        }

        if (maxBlue - minBlue > widest)
        {
            widest = maxBlue - minBlue;
            channel = 2;
        }

        return widest;
    }

    /// <summary>Weighted average colour of one box, so a large flat area dominates its palette entry.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="start">The start.</param>
    /// <param name="length">The maximum length.</param>
    /// <returns>The weighted average colour of the box.</returns>
    private static SKColor AverageColor(ColorCount[] entries, int start, int length)
    {
        long red = 0, green = 0, blue = 0, weight = 0;

        for (var i = start; i < start + length; i++)
        {
            var entry = entries[i];

            red += GetChannel(entry.Key, 0) * (long)entry.Count;
            green += GetChannel(entry.Key, 1) * (long)entry.Count;
            blue += GetChannel(entry.Key, 2) * (long)entry.Count;
            weight += entry.Count;
        }

        if (weight == 0)
            return SKColors.Black;

        return new SKColor(
            (byte)Math.Clamp(red / weight, 0, 255),
            (byte)Math.Clamp(green / weight, 0, 255),
            (byte)Math.Clamp(blue / weight, 0, 255));
    }

    /// <summary>Pulls one 8-bit channel out of the packed RGB key.</summary>
    /// <param name="key">The packed RGB key.</param>
    /// <param name="channel">The channel.</param>
    /// <returns>The value of the requested channel.</returns>
    private static int GetChannel(uint key, int channel) => channel switch
    {
        0 => (int)((key >> 16) & 0xFF),
        1 => (int)((key >> 8) & 0xFF),
        _ => (int)(key & 0xFF),
    };

    private static SKColor ToColor(uint key) =>
        new((byte)GetChannel(key, 0), (byte)GetChannel(key, 1), (byte)GetChannel(key, 2));

    private readonly record struct ColorCount(uint Key, int Count);
    #endregion
}
