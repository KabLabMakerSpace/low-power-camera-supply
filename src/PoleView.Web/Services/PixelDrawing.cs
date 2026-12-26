namespace PoleView.Web.Services;

/// <summary>
/// Fast, dependency-free vector and 5x7 pixel-font drawing primitives for Rgb24 frame buffers.
/// </summary>
public static class PixelDrawing
{
    private static readonly Dictionary<char, byte[]> Font5x7 = new()
    {
        ['0'] = [0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E],
        ['1'] = [0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E],
        ['2'] = [0x0E, 0x11, 0x01, 0x06, 0x08, 0x10, 0x1F],
        ['3'] = [0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E],
        ['4'] = [0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02],
        ['5'] = [0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E],
        ['6'] = [0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E],
        ['7'] = [0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08],
        ['8'] = [0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E],
        ['9'] = [0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C],
        ['A'] = [0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        ['B'] = [0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E],
        ['C'] = [0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E],
        ['D'] = [0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C],
        ['E'] = [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F],
        ['F'] = [0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10],
        ['G'] = [0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F],
        ['H'] = [0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11],
        ['I'] = [0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E],
        ['J'] = [0x07, 0x02, 0x02, 0x02, 0x02, 0x12, 0x0C],
        ['K'] = [0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11],
        ['L'] = [0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F],
        ['M'] = [0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11],
        ['N'] = [0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11],
        ['O'] = [0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        ['P'] = [0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10],
        ['Q'] = [0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D],
        ['R'] = [0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11],
        ['S'] = [0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E],
        ['T'] = [0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04],
        ['U'] = [0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E],
        ['V'] = [0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04],
        ['W'] = [0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11],
        ['X'] = [0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11],
        ['Y'] = [0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04],
        ['Z'] = [0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F],
        ['.'] = [0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C],
        [':'] = [0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00],
        ['-'] = [0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00],
        ['/'] = [0x01, 0x01, 0x02, 0x04, 0x08, 0x10, 0x10],
        ['('] = [0x02, 0x04, 0x08, 0x08, 0x08, 0x04, 0x02],
        [')'] = [0x08, 0x04, 0x02, 0x02, 0x02, 0x04, 0x08],
        ['°'] = [0x06, 0x09, 0x06, 0x00, 0x00, 0x00, 0x00],
        [' '] = [0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00]
    };

    public static void BlendPixel(Rgb24[] buffer, int width, int height, int x, int y, Rgb24 color, float alpha)
    {
        if ((uint)x >= (uint)width || (uint)y >= (uint)height || alpha <= 0f)
        {
            return;
        }

        int idx = y * width + x;
        if (alpha >= 0.999f)
        {
            buffer[idx] = color;
            return;
        }

        var bg = buffer[idx];
        float inv = 1f - alpha;
        buffer[idx] = new Rgb24(
            (byte)Math.Clamp(bg.R * inv + color.R * alpha, 0f, 255f),
            (byte)Math.Clamp(bg.G * inv + color.G * alpha, 0f, 255f),
            (byte)Math.Clamp(bg.B * inv + color.B * alpha, 0f, 255f));
    }

    public static void FillRect(Rgb24[] buffer, int width, int height, int x, int y, int rectW, int rectH, Rgb24 color, float alpha = 1f)
    {
        int x0 = Math.Max(0, x);
        int y0 = Math.Max(0, y);
        int x1 = Math.Min(width, x + rectW);
        int y1 = Math.Min(height, y + rectH);

        for (int py = y0; py < y1; py++)
        {
            for (int px = x0; px < x1; px++)
            {
                BlendPixel(buffer, width, height, px, py, color, alpha);
            }
        }
    }

    public static void FillCircle(Rgb24[] buffer, int width, int height, double cx, double cy, double radius, Rgb24 color, float alpha = 1f)
    {
        int x0 = Math.Max(0, (int)Math.Floor(cx - radius));
        int x1 = Math.Min(width - 1, (int)Math.Ceiling(cx + radius));
        int y0 = Math.Max(0, (int)Math.Floor(cy - radius));
        int y1 = Math.Min(height - 1, (int)Math.Ceiling(cy + radius));
        double r2 = radius * radius;

        for (int py = y0; py <= y1; py++)
        {
            double dy = py - cy;
            for (int px = x0; px <= x1; px++)
            {
                double dx = px - cx;
                if (dx * dx + dy * dy <= r2)
                {
                    BlendPixel(buffer, width, height, px, py, color, alpha);
                }
            }
        }
    }

    public static void DrawCircle(Rgb24[] buffer, int width, int height, double cx, double cy, double radius, Rgb24 color, float alpha = 0.65f, bool dashed = false)
    {
        int steps = Math.Max(48, (int)(2.0 * Math.PI * radius));
        for (int i = 0; i < steps; i++)
        {
            if (dashed && (i / 6) % 2 == 1)
            {
                continue;
            }

            double angle = (2.0 * Math.PI * i) / steps;
            int px = (int)Math.Round(cx + radius * Math.Cos(angle));
            int py = (int)Math.Round(cy + radius * Math.Sin(angle));
            BlendPixel(buffer, width, height, px, py, color, alpha);
        }
    }

    public static void DrawLine(Rgb24[] buffer, int width, int height, int x0, int y0, int x1, int y1, Rgb24 color, float alpha = 0.8f, bool dashed = false)
    {
        int dx = Math.Abs(x1 - x0);
        int dy = Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;
        int step = 0;

        while (true)
        {
            if (!dashed || (step / 5) % 2 == 0)
            {
                BlendPixel(buffer, width, height, x0, y0, color, alpha);
            }

            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }

            step++;
        }
    }

    public static int MeasureTextWidth(string text, int scale = 1)
        => string.IsNullOrEmpty(text) ? 0 : (text.Length * 6 - 1) * scale;

    public static void DrawTextWithBadge(
        Rgb24[] buffer,
        int width,
        int height,
        int x,
        int y,
        string text,
        Rgb24 fg,
        Rgb24 bg,
        float bgAlpha = 0.72f,
        int scale = 1,
        int padding = 4)
    {
        int textW = MeasureTextWidth(text, scale);
        int textH = 7 * scale;
        FillRect(buffer, width, height, x - padding, y - padding, textW + padding * 2, textH + padding * 2, bg, bgAlpha);
        DrawText(buffer, width, height, x, y, text, fg, scale);
    }

    public static void DrawText(Rgb24[] buffer, int width, int height, int x, int y, string text, Rgb24 color, int scale = 1)
    {
        int cursorX = x;
        foreach (char rawChar in text)
        {
            char c = char.ToUpperInvariant(rawChar);
            if (!Font5x7.TryGetValue(c, out byte[]? glyph))
            {
                glyph = Font5x7[' '];
            }

            for (int row = 0; row < 7; row++)
            {
                byte bits = glyph[row];
                for (int col = 0; col < 5; col++)
                {
                    if ((bits & (1 << (4 - col))) == 0)
                    {
                        continue;
                    }

                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            BlendPixel(buffer, width, height, cursorX + col * scale + sx, y + row * scale + sy, color, 1f);
                        }
                    }
                }
            }

            cursorX += 6 * scale;
        }
    }
}
