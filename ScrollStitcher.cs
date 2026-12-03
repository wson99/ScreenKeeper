using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ScreenCapture;

// Builds one tall image from scroll frames. Each frame is aligned to the previous one by
// matching row hashes over the columns that actually scroll (static sidebars are ignored),
// and only rows not already in the composite are added. Static headers/toolbars therefore
// appear once, at the top.
internal sealed class ScrollStitcher : IDisposable
{
    private const int StripWidth = 8;
    private const int ScrollbarMargin = 24;      // right edge ignored: the scrollbar thumb moves with the scroll
    private const double ScrollingStripRows = 0.05; // a strip scrolls if this share of its rows changed
    private const double MinMatchRatio = 0.5;
    private const int MinMatchedRows = 10;
    private const int MinOverlap = 20;

    private readonly struct Row
    {
        public Row(ulong hash, bool informative) { Hash = hash; Informative = informative; }
        public ulong Hash { get; }
        public bool Informative { get; } // false for single-color rows, which match at any shift
    }

    private sealed class Strips
    {
        public int Height, Count;
        public ulong[] Hash = Array.Empty<ulong>();
        public int[] Color = Array.Empty<int>(); // pixel color if the strip row is a single color, else -1
    }

    private Bitmap? _composite;
    private Strips? _last;
    private int _pos; // y of the last frame's top edge inside the composite
    private int _footer; // static rows at the bottom of the composite (scrollbar), kept only once

    public Bitmap? Composite => _composite;
    public int FrameCount { get; private set; }

    // Returns true if the composite changed.
    public bool Add(Bitmap frame)
    {
        var strips = ComputeStrips(frame);

        if (_composite == null || _last == null)
        {
            _composite = new Bitmap(frame);
            _last = strips;
            FrameCount = 1;
            return true;
        }

        int w = _composite.Width, h = _last.Height;
        if (frame.Width != w || frame.Height != h || strips.Count != _last.Count) return false;

        var mask = ScrollingStrips(_last, strips);
        if (mask == null) return false; // nothing scrolled

        int shift = FindShift(Combine(_last, mask), Combine(strips, mask), out int footer);
        if (shift == 0) return false;

        if (FrameCount == 1) _footer = footer; // the first frame's bottom rows are the same static footer
        _last = strips;
        _pos += shift;
        FrameCount++;

        int oldH = _composite.Height;
        int contentBottom = oldH - _footer;
        int frameContentBottom = _pos + h - footer;
        int top = Math.Min(0, _pos);
        bool extend = frameContentBottom > contentBottom;
        if (top == 0 && !extend) return false; // frame only shows content already captured

        var grown = new Bitmap(w, (extend ? frameContentBottom + footer : oldH) - top);
        using (var g = Graphics.FromImage(grown))
        {
            g.Clear(Color.White);
            // When extending, the old footer is dropped and the newest one is drawn at the end.
            int keep = extend ? contentBottom : oldH;
            g.DrawImage(_composite,
                new Rectangle(0, -top, w, keep), new Rectangle(0, 0, w, keep), GraphicsUnit.Pixel);

            if (top < 0)
                DrawRows(g, frame, srcY: 0, destY: 0, count: -_pos);
            if (extend)
            {
                int srcY = Math.Max(0, contentBottom - _pos);
                DrawRows(g, frame, srcY, destY: contentBottom - top, count: h - footer - srcY);
                DrawRows(g, frame, srcY: h - footer, destY: frameContentBottom - top, count: footer);
                _footer = footer;
            }
        }

        _composite.Dispose();
        _composite = grown;
        _pos -= top;
        return true;
    }

    public void Dispose()
    {
        _composite?.Dispose();
        _composite = null;
    }

    private static void DrawRows(Graphics g, Bitmap frame, int srcY, int destY, int count)
    {
        if (count <= 0) return;
        g.DrawImage(frame,
            new Rectangle(0, destY, frame.Width, count),
            new Rectangle(0, srcY, frame.Width, count),
            GraphicsUnit.Pixel);
    }

    // Strips whose content changed between frames; null if none did.
    private static bool[]? ScrollingStrips(Strips prev, Strips curr)
    {
        int n = prev.Count, h = prev.Height;
        var mask = new bool[n];
        bool any = false;
        for (int j = 0; j < n; j++)
        {
            int changed = 0;
            for (int y = 0; y < h; y++)
                if (prev.Hash[y * n + j] != curr.Hash[y * n + j]) changed++;
            mask[j] = changed >= h * ScrollingStripRows;
            any |= mask[j];
        }
        if (!any) return null;

        // Strips on the edge of the scrolling area can straddle a static sidebar; drop them.
        var core = new bool[n];
        bool anyCore = false;
        for (int j = 0; j < n; j++)
        {
            core[j] = mask[j] && (j == 0 || mask[j - 1]) && (j == n - 1 || mask[j + 1]);
            anyCore |= core[j];
        }
        return anyCore ? core : mask;
    }

    private static Row[] Combine(Strips s, bool[] mask)
    {
        int n = s.Count;
        var rows = new Row[s.Height];
        for (int y = 0; y < rows.Length; y++)
        {
            ulong hash = 14695981039346656037UL;
            int firstColor = -2;
            bool informative = false;
            for (int j = 0; j < n; j++)
            {
                if (!mask[j]) continue;
                hash = (hash ^ s.Hash[y * n + j]) * 1099511628211UL;
                int c = s.Color[y * n + j];
                if (firstColor == -2) firstColor = c;
                if (c == -1 || c != firstColor) informative = true;
            }
            rows[y] = new Row(hash, informative);
        }
        return rows;
    }

    // Finds s where curr row k == prev row k+s (s > 0 means scrolled down). With no overlap,
    // assumes a one-page scroll down. footer is the number of static rows at the bottom
    // (horizontal scrollbar, status bar) that must only appear once, at the end.
    private static int FindShift(Row[] prev, Row[] curr, out int footer)
    {
        int h = prev.Length;
        footer = 0;

        // Rows unchanged at zero shift are static (header, toolbar): they say nothing about scrolling.
        var isStatic = new bool[h];
        int changed = 0;
        for (int y = 0; y < h; y++)
        {
            isStatic[y] = prev[y].Hash == curr[y].Hash;
            if (!isStatic[y]) changed++;
        }
        if (changed < MinMatchedRows) return 0; // only noise (caret, animation) changed

        int firstChanged = Array.FindIndex(isStatic, st => !st);
        int lastChanged = Array.FindLastIndex(isStatic, st => !st);
        int band = lastChanged - firstChanged + 1; // height of the scrolling area, used if no overlap is found

        for (int y = lastChanged + 1; y < h; y++)
        {
            if (curr[y].Informative) { footer = h - lastChanged - 1; break; }
        }
        if (footer > h / 3) footer = 0;

        int best = 0, bestShift = 0;
        int limit = Math.Max(0, h - MinOverlap);
        for (int s = -limit; s <= limit; s++)
        {
            int matched = 0, total = 0;
            int to = Math.Min(h, h - s);
            for (int k = Math.Max(0, -s); k < to; k++)
            {
                Row c = curr[k], p = prev[k + s];
                if (!c.Informative && !p.Informative) continue;
                if (isStatic[k] || isStatic[k + s]) continue;
                total++;
                if (c.Hash == p.Hash) matched++;
            }

            if (matched >= MinMatchedRows && matched >= total * MinMatchRatio && matched > best)
            {
                best = matched;
                bestShift = s;
            }
        }

        return best > 0 ? bestShift : band;
    }

    private static Strips ComputeStrips(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        int cols = w > ScrollbarMargin * 4 ? w - ScrollbarMargin : w;
        int n = Math.Max(1, cols / StripWidth);

        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int strideInts = data.Stride / 4;
        var pixels = new int[strideInts * h];
        try { Marshal.Copy(data.Scan0, pixels, 0, pixels.Length); }
        finally { bmp.UnlockBits(data); }

        var result = new Strips { Height = h, Count = n, Hash = new ulong[h * n], Color = new int[h * n] };
        for (int y = 0; y < h; y++)
        {
            for (int j = 0; j < n; j++)
            {
                int offset = y * strideInts + j * StripWidth;
                int width = Math.Min(StripWidth, w - j * StripWidth);
                int first = pixels[offset] & 0xFFFFFF;
                ulong hash = 14695981039346656037UL;
                bool uniform = true;
                for (int x = 0; x < width; x++)
                {
                    int px = pixels[offset + x] & 0xFFFFFF;
                    if (px != first) uniform = false;
                    hash = (hash ^ (uint)px) * 1099511628211UL;
                }
                result.Hash[y * n + j] = hash;
                result.Color[y * n + j] = uniform ? first : -1;
            }
        }
        return result;
    }
}
