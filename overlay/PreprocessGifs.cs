// PreprocessGifs.cs - Flood-fill white-background removal + anti-halo + sprite-sheet packer for Gemini-chan 8 GIFs.
// Compiled and run via .NET Framework 4.x csc.exe (zero external dependencies).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PreprocessGifs
{
    internal class ActionSpec
    {
        public string Key;
        public string FileName;
        public bool SoftBottomFade;
        public ActionSpec(string key, string fileName, bool softBottomFade)
        {
            Key = key;
            FileName = fileName;
            SoftBottomFade = softBottomFade;
        }
    }

    internal static class Program
    {
        private static readonly ActionSpec[] Specs = new ActionSpec[]
        {
            new ActionSpec("greeting",  "打招呼.gif",   false),
            new ActionSpec("idle",      "待机.gif",     false),
            new ActionSpec("walk",      "走路.gif",     false),
            new ActionSpec("happy_pet", "摸头.gif",     true),
            new ActionSpec("dragged",   "被拎起来.gif", false),
            new ActionSpec("sleep",     "打瞌睡.gif",   false),
            new ActionSpec("tsundere",  "傲娇.gif",     false),
            new ActionSpec("sigh",      "叹气.gif",     false)
        };

        public static int Main(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: PreprocessGifs.exe <srcGifDir> <outAnimDir> [verifyPngPath]");
                return 1;
            }
            string srcDir = args[0];
            string outDir = args[1];
            string verifyPath = args.Length >= 3 ? args[2] : "";
            Directory.CreateDirectory(outDir);

            List<string> manifestEntries = new List<string>();
            List<Bitmap> verifySamples = new List<Bitmap>();
            List<string> verifyLabels = new List<string>();

            foreach (ActionSpec spec in Specs)
            {
                string srcPath = Path.Combine(srcDir, spec.FileName);
                if (!File.Exists(srcPath))
                {
                    Console.WriteLine("MISSING: " + srcPath);
                    return 2;
                }

                Console.Write("Processing " + spec.Key + " (" + spec.FileName + ")... ");
                using (Image gif = Image.FromFile(srcPath))
                {
                    FrameDimension dim = new FrameDimension(gif.FrameDimensionsList[0]);
                    int frameCount = gif.GetFrameCount(dim);
                    int w = gif.Width;
                    int h = gif.Height;

                    int[] delays = ReadFrameDelays(gif, frameCount);
                    List<Bitmap> cleanFrames = new List<Bitmap>(frameCount);

                    int minX = w, minY = h, maxX = -1, maxY = -1;

                    for (int f = 0; f < frameCount; f++)
                    {
                        gif.SelectActiveFrame(dim, f);
                        Bitmap frameBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                        using (Graphics g = Graphics.FromImage(frameBmp))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.DrawImage(gif, 0, 0, w, h);
                        }

                        RemoveWhiteBackgroundFloodFill(frameBmp, spec.SoftBottomFade);

                        int fx0, fy0, fx1, fy1;
                        FindAlphaBounds(frameBmp, out fx0, out fy0, out fx1, out fy1);
                        if (fx1 >= fx0 && fy1 >= fy0)
                        {
                            if (fx0 < minX) minX = fx0;
                            if (fy0 < minY) minY = fy0;
                            if (fx1 > maxX) maxX = fx1;
                            if (fy1 > maxY) maxY = fy1;
                        }
                        cleanFrames.Add(frameBmp);
                    }

                    // Add small safety padding around tight bounding box
                    int pad = 4;
                    minX = Math.Max(0, minX - pad);
                    minY = Math.Max(0, minY - pad);
                    maxX = Math.Min(w - 1, maxX + pad);
                    maxY = Math.Min(h - 1, maxY + pad);
                    int cropW = Math.Max(16, maxX - minX + 1);
                    int cropH = Math.Max(16, maxY - minY + 1);

                    // Pack into a 6-column sprite sheet PNG
                    int cols = Math.Min(6, frameCount);
                    int rows = (frameCount + cols - 1) / cols;
                    using (Bitmap sheet = new Bitmap(cols * cropW, rows * cropH, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(sheet))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.Clear(Color.Transparent);
                            for (int f = 0; f < frameCount; f++)
                            {
                                int c = f % cols;
                                int r = f / cols;
                                g.DrawImage(
                                    cleanFrames[f],
                                    new Rectangle(c * cropW, r * cropH, cropW, cropH),
                                    new Rectangle(minX, minY, cropW, cropH),
                                    GraphicsUnit.Pixel);
                            }
                        }
                        string outPng = Path.Combine(outDir, spec.Key + ".png");
                        sheet.Save(outPng, ImageFormat.Png);
                    }

                    // Keep a sample cropped frame for visual verification
                    int sampleIdx = Math.Min(12, frameCount - 1);
                    Bitmap sample = new Bitmap(cropW, cropH, PixelFormat.Format32bppArgb);
                    using (Graphics gs = Graphics.FromImage(sample))
                    {
                        gs.CompositingMode = CompositingMode.SourceCopy;
                        gs.DrawImage(cleanFrames[sampleIdx], new Rectangle(0, 0, cropW, cropH), new Rectangle(minX, minY, cropW, cropH), GraphicsUnit.Pixel);
                    }
                    verifySamples.Add(sample);
                    verifyLabels.Add(spec.Key);

                    foreach (Bitmap b in cleanFrames) b.Dispose();

                    int avgDelay = delays.Length > 0 ? delays[0] : 100;
                    if (avgDelay < 40) avgDelay = 100;

                    StringBuilder dsb = new StringBuilder();
                    dsb.Append("[");
                    for (int i = 0; i < delays.Length; i++)
                    {
                        if (i > 0) dsb.Append(",");
                        dsb.Append(delays[i] >= 30 ? delays[i] : 100);
                    }
                    dsb.Append("]");

                    manifestEntries.Add(string.Format(
                        "    \"{0}\": {{\"sheet\": \"{0}.png\", \"frames\": {1}, \"cols\": {2}, \"rows\": {3}, \"frame_w\": {4}, \"frame_h\": {5}, \"delay_ms\": {6}, \"delays\": {7}}}",
                        spec.Key, frameCount, cols, rows, cropW, cropH, avgDelay, dsb.ToString()));

                    Console.WriteLine(string.Format("OK ({0} frames, {1}x{2} cropped from {3}x{4})", frameCount, cropW, cropH, w, h));
                }
            }

            string manifestJson = "{\n  \"version\": 1,\n  \"actions\": {\n" + string.Join(",\n", manifestEntries.ToArray()) + "\n  }\n}\n";
            File.WriteAllText(Path.Combine(outDir, "manifest.json"), manifestJson, new UTF8Encoding(false));

            if (!string.IsNullOrEmpty(verifyPath) && verifySamples.Count > 0)
            {
                SaveVerificationSheet(verifySamples, verifyLabels, verifyPath);
            }
            foreach (Bitmap s in verifySamples) s.Dispose();
            return 0;
        }

        private static int[] ReadFrameDelays(Image gif, int frameCount)
        {
            int[] res = new int[frameCount];
            for (int i = 0; i < frameCount; i++) res[i] = 100;
            try
            {
                PropertyItem prop = gif.GetPropertyItem(0x5100);
                if (prop != null && prop.Value != null)
                {
                    for (int i = 0; i < frameCount && (i * 4 + 3) < prop.Value.Length; i++)
                    {
                        int cs = BitConverter.ToInt32(prop.Value, i * 4);
                        res[i] = cs > 0 ? cs * 10 : 100;
                    }
                }
            }
            catch { }
            return res;
        }

        private static bool IsBgCandidate(byte r, byte g, byte b)
        {
            int maxC = Math.Max(r, Math.Max(g, b));
            int minC = Math.Min(r, Math.Min(g, b));
            int sat = maxC - minC;
            // Pure/near-white background (GIF palette white is ~248-255, edge blend down to ~234)
            return minC >= 234 && sat <= 18;
        }

        private static bool IsStrongWhiteHole(byte r, byte g, byte b)
        {
            int maxC = Math.Max(r, Math.Max(g, b));
            int minC = Math.Min(r, Math.Min(g, b));
            int sat = maxC - minC;
            return minC >= 244 && sat <= 10;
        }

        private static void RemoveWhiteBackgroundFloodFill(Bitmap bmp, bool softBottomFade)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            int total = w * h;
            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                // 1. Exterior BFS flood fill from all 4 image edges
                byte[] bgMask = new byte[total]; // 1 = exterior bg
                int[] queue = new int[total];
                int qHead = 0, qTail = 0;

                // Seed top and bottom rows
                for (int x = 0; x < w; x++)
                {
                    TrySeed(x, 0, w, stride, buf, bgMask, queue, ref qTail);
                    TrySeed(x, h - 1, w, stride, buf, bgMask, queue, ref qTail);
                }
                // Seed left and right cols
                for (int y = 0; y < h; y++)
                {
                    TrySeed(0, y, w, stride, buf, bgMask, queue, ref qTail);
                    TrySeed(w - 1, y, w, stride, buf, bgMask, queue, ref qTail);
                }

                int[] dx4 = new int[] { -1, 1, 0, 0 };
                int[] dy4 = new int[] { 0, 0, -1, 1 };

                while (qHead < qTail)
                {
                    int p = queue[qHead++];
                    int px = p % w;
                    int py = p / w;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = px + dx4[k];
                        int ny = py + dy4[k];
                        if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                        int np = ny * w + nx;
                        if (bgMask[np] != 0) continue;
                        int off = ny * stride + nx * 4;
                        if (IsBgCandidate(buf[off + 2], buf[off + 1], buf[off]))
                        {
                            bgMask[np] = 1;
                            queue[qTail++] = np;
                        }
                    }
                }

                // 2. Clean enclosed pure-white background holes (between hair strands / legs / arms)
                // Only remove enclosed components whose pixels are strictly background-white (>=246, sat<=7)
                // and lie outside the white skirt/socks/breath center or are surrounded by dark outlines (not pale skin/white fabric).
                byte[] visited = new byte[total];
                int[] compQueue = new int[total];
                for (int y = 1; y < h - 1; y++)
                {
                    for (int x = 1; x < w - 1; x++)
                    {
                        int p0 = y * w + x;
                        if (bgMask[p0] != 0 || visited[p0] != 0) continue;
                        int off0 = y * stride + x * 4;
                        if (!IsStrongWhiteHole(buf[off0 + 2], buf[off0 + 1], buf[off0])) continue;

                        int ch = 0, ct = 0;
                        visited[p0] = 1;
                        compQueue[ct++] = p0;
                        int darkBorder = 0;
                        int totalBorder = 0;

                        while (ch < ct)
                        {
                            int cp = compQueue[ch++];
                            int cx = cp % w;
                            int cy = cp / w;
                            for (int k = 0; k < 4; k++)
                            {
                                int nx = cx + dx4[k];
                                int ny = cy + dy4[k];
                                if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                                int np = ny * w + nx;
                                if (bgMask[np] != 0) continue;
                                int noff = ny * stride + nx * 4;
                                byte nr = buf[noff + 2], ng = buf[noff + 1], nb = buf[noff];
                                if (IsStrongWhiteHole(nr, ng, nb))
                                {
                                    if (visited[np] == 0)
                                    {
                                        visited[np] = 1;
                                        compQueue[ct++] = np;
                                    }
                                }
                                else
                                {
                                    totalBorder++;
                                    int lum = (nr * 3 + ng * 6 + nb) / 10;
                                    // Purple/blue hair or dark outline surrounding a background hole has lower lum or higher saturation
                                    int sat = Math.Max(nr, Math.Max(ng, nb)) - Math.Min(nr, Math.Min(ng, nb));
                                    if (lum < 195 || sat > 28) darkBorder++;
                                }
                            }
                        }

                        // A true background hole trapped between hair/legs/arms is mostly framed by colored hair/dark lineart,
                        // whereas highlights on white socks/skirt are framed by light-gray/off-white shading.
                        if ((ct >= 12 && totalBorder > 0 && ((double)darkBorder / totalBorder) >= 0.56) ||
                            (ct >= 120 && totalBorder > 0 && ((double)darkBorder / totalBorder) >= 0.34))
                        {
                            for (int i = 0; i < ct; i++)
                            {
                                bgMask[compQueue[i]] = 1;
                            }
                        }
                    }
                }

                // 3. Apply transparency to bgMask
                for (int y = 0; y < h; y++)
                {
                    int rowOff = y * stride;
                    int mRow = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        if (bgMask[mRow + x] != 0)
                        {
                            int off = rowOff + x * 4;
                            buf[off] = 0;
                            buf[off + 1] = 0;
                            buf[off + 2] = 0;
                            buf[off + 3] = 0;
                        }
                    }
                }

                // 4. Soft edge anti-halo (2 passes): decontaminate white fringe on pixels bordering transparent bg
                byte[] nextBuf = new byte[buf.Length];
                Buffer.BlockCopy(buf, 0, nextBuf, 0, buf.Length);
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int y = 1; y < h - 1; y++)
                    {
                        int rowOff = y * stride;
                        for (int x = 1; x < w - 1; x++)
                        {
                            int off = rowOff + x * 4;
                            byte a = buf[off + 3];
                            if (a == 0) continue;

                            bool touchesTrans =
                                buf[off - 4 + 3] == 0 ||
                                buf[off + 4 + 3] == 0 ||
                                buf[off - stride + 3] == 0 ||
                                buf[off + stride + 3] == 0;
                            if (!touchesTrans) continue;

                            int r = buf[off + 2];
                            int g = buf[off + 1];
                            int b = buf[off];
                            int minC = Math.Min(r, Math.Min(g, b));
                            int maxC = Math.Max(r, Math.Max(g, b));
                            int sat = maxC - minC;

                            // Fringe pixel blended with white background: recover true color & proportional alpha
                            if (minC >= 205 && sat <= 38)
                            {
                                double whiteness = (minC - 185.0) / 70.0; // 0.28 .. 1.0
                                if (whiteness > 1.0) whiteness = 1.0;
                                double newAlphaF = Math.Max(0.0, 1.0 - whiteness * (pass == 0 ? 1.05 : 0.72));
                                int newA = (int)Math.Round(a * newAlphaF);
                                if (newA < 18)
                                {
                                    nextBuf[off] = 0;
                                    nextBuf[off + 1] = 0;
                                    nextBuf[off + 2] = 0;
                                    nextBuf[off + 3] = 0;
                                }
                                else
                                {
                                    // Un-premultiply white halo: C_fg = (C - (1 - alpha)*252) / alpha
                                    double af = newA / 255.0;
                                    int nr = ClampByte((int)Math.Round((r - (1.0 - af) * 252.0) / Math.Max(0.25, af)));
                                    int ng = ClampByte((int)Math.Round((g - (1.0 - af) * 252.0) / Math.Max(0.25, af)));
                                    int nb = ClampByte((int)Math.Round((b - (1.0 - af) * 252.0) / Math.Max(0.25, af)));
                                    nextBuf[off + 2] = (byte)nr;
                                    nextBuf[off + 1] = (byte)ng;
                                    nextBuf[off] = (byte)nb;
                                    nextBuf[off + 3] = (byte)newA;
                                }
                            }
                            else if (pass == 0 && minC >= 165)
                            {
                                // Gentle anti-alias soften on semi-light outer rim
                                nextBuf[off + 3] = (byte)Math.Round(a * 0.88);
                            }
                        }
                    }
                    Buffer.BlockCopy(nextBuf, 0, buf, 0, buf.Length);
                }

                // 5. Optional soft bottom feathering for half-body closeup (happy_pet)
                if (softBottomFade)
                {
                    int fadeH = 26;
                    for (int y = h - fadeH; y < h; y++)
                    {
                        double factor = (double)(h - 1 - y) / (double)fadeH;
                        if (factor < 0.0) factor = 0.0;
                        if (factor > 1.0) factor = 1.0;
                        factor = factor * factor * (3.0 - 2.0 * factor); // smoothstep
                        int rowOff = y * stride;
                        for (int x = 0; x < w; x++)
                        {
                            int off = rowOff + x * 4;
                            buf[off + 3] = (byte)Math.Round(buf[off + 3] * factor);
                        }
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private static void TrySeed(int x, int y, int w, int stride, byte[] buf, byte[] bgMask, int[] queue, ref int qTail)
        {
            int p = y * w + x;
            if (bgMask[p] != 0) return;
            int off = y * stride + x * 4;
            if (IsBgCandidate(buf[off + 2], buf[off + 1], buf[off]))
            {
                bgMask[p] = 1;
                queue[qTail++] = p;
            }
        }

        private static int ClampByte(int v)
        {
            if (v < 0) return 0;
            if (v > 255) return 255;
            return v;
        }

        private static void FindAlphaBounds(Bitmap bmp, out int minX, out int minY, out int maxX, out int maxY)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            minX = w; minY = h; maxX = -1; maxY = -1;
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                for (int y = 0; y < h; y++)
                {
                    int rowOff = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        if (buf[rowOff + x * 4 + 3] > 20)
                        {
                            if (x < minX) minX = x;
                            if (y < minY) minY = y;
                            if (x > maxX) maxX = x;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private static void SaveVerificationSheet(List<Bitmap> samples, List<string> labels, string outPath)
        {
            int cellW = 360;
            int cellH = 620;
            using (Bitmap sheet = new Bitmap(cellW * 4, cellH * 2, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            {
                // Dark slate checkerboard to expose any white halo immediately
                for (int y = 0; y < sheet.Height; y += 16)
                {
                    for (int x = 0; x < sheet.Width; x += 16)
                    {
                        bool odd = ((x / 16) + (y / 16)) % 2 == 1;
                        using (SolidBrush br = new SolidBrush(odd ? Color.FromArgb(30, 32, 48) : Color.FromArgb(40, 42, 62)))
                        {
                            g.FillRectangle(br, x, y, 16, 16);
                        }
                    }
                }
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (Font font = new Font("Segoe UI", 14, FontStyle.Bold))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(230, 224, 255)))
                {
                    for (int i = 0; i < samples.Count && i < 8; i++)
                    {
                        int col = i % 4;
                        int row = i / 4;
                        Bitmap s = samples[i];
                        int dx = col * cellW + (cellW - s.Width) / 2;
                        int dy = row * cellH + (cellH - s.Height) / 2;
                        g.DrawImage(s, dx, dy, s.Width, s.Height);
                        g.DrawString(labels[i], font, tb, col * cellW + 10, row * cellH + 8);
                    }
                }
                sheet.Save(outPath, ImageFormat.Png);
            }
        }
    }
}
