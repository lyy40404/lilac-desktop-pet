using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lilac
{
    /// <summary>
    /// Rasterizes a 5x5-vertex triangle patch mesh into a fixed-size Pbgra32 bitmap.
    /// Vertices are laid out row-major on the regular grid (0,0)..(width,height);
    /// each Warp call always samples the immutable Pbgra32 source cache.
    /// </summary>
    internal sealed class PatchGrid
    {
        private const int GridN = 5;
        private const int GridCount = 25;
        private const double EdgeEpsilon = 1e-9;
        private const double MinArea = 1e-12;
        private const double FracScale = 65536.0;
        private const int FracOne = 65536;

        private readonly int width;
        private readonly int height;
        private readonly int paddedStride;
        private readonly int[] paddedSource;
        private readonly int[] destination;
        private readonly WriteableBitmap output;
        private readonly double[] restX;
        private readonly double[] restY;
        private readonly double[] warpedX;
        private readonly double[] warpedY;

        public BitmapSource Image
        {
            get { return output; }
        }

        public PatchGrid(BitmapSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }

            width = source.PixelWidth;
            height = source.PixelHeight;
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("Source must have positive pixel dimensions.", "source");
            }

            // Take one immutable Pbgra32 snapshot of the source. All later warps sample only this cache.
            FormatConvertedBitmap converted = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
            int[] sourcePixels = new int[width * height];
            converted.CopyPixels(sourcePixels, width * 4, 0);

            // Replicate edge texels into a one-pixel padding so clamped bilinear taps never branch.
            paddedStride = width + 2;
            paddedSource = new int[paddedStride * (height + 2)];
            for (int py = 0; py < height + 2; py++)
            {
                int sy = py - 1;
                if (sy < 0)
                {
                    sy = 0;
                }
                else if (sy >= height)
                {
                    sy = height - 1;
                }

                int dstRow = py * paddedStride;
                int srcRow = sy * width;
                for (int px = 0; px < paddedStride; px++)
                {
                    int sx = px - 1;
                    if (sx < 0)
                    {
                        sx = 0;
                    }
                    else if (sx >= width)
                    {
                        sx = width - 1;
                    }

                    paddedSource[dstRow + px] = sourcePixels[srcRow + sx];
                }
            }

            destination = new int[width * height];
            restX = new double[GridCount];
            restY = new double[GridCount];
            warpedX = new double[GridCount];
            warpedY = new double[GridCount];
            for (int row = 0; row < GridN; row++)
            {
                double y = row * height / 4.0;
                for (int col = 0; col < GridN; col++)
                {
                    int k = row * GridN + col;
                    restX[k] = col * width / 4.0;
                    restY[k] = y;
                }
            }

            double dpiX = source.DpiX > 0.0 ? source.DpiX : 96.0;
            double dpiY = source.DpiY > 0.0 ? source.DpiY : 96.0;
            output = new WriteableBitmap(width, height, dpiX, dpiY, PixelFormats.Pbgra32, null);

            double[] zeros = new double[GridCount];
            Warp(zeros, zeros);
        }

        /// <summary>
        /// Warps the cached source using 25 row-major vertex displacements (pixels).
        /// dx[k]/dy[k] are offsets from the rest-position grid vertices.
        /// </summary>
        public void Warp(double[] dx, double[] dy)
        {
            if (dx == null)
            {
                throw new ArgumentNullException("dx");
            }
            if (dy == null)
            {
                throw new ArgumentNullException("dy");
            }
            if (dx.Length != GridCount)
            {
                throw new ArgumentException("dx must contain 25 displacements.", "dx");
            }
            if (dy.Length != GridCount)
            {
                throw new ArgumentException("dy must contain 25 displacements.", "dy");
            }

            for (int k = 0; k < GridCount; k++)
            {
                double ox = dx[k];
                double oy = dy[k];
                if (double.IsNaN(ox) || double.IsInfinity(ox) || double.IsNaN(oy) || double.IsInfinity(oy))
                {
                    throw new ArgumentException("Displacements must be finite.");
                }

                warpedX[k] = restX[k] + ox;
                warpedY[k] = restY[k] + oy;
            }

            // Outside the warped triangles must be transparent on every frame.
            Array.Clear(destination, 0, destination.Length);

            for (int row = 0; row < GridN - 1; row++)
            {
                for (int col = 0; col < GridN - 1; col++)
                {
                    int a = row * GridN + col;
                    int b = a + 1;
                    int c = a + GridN + 1;
                    int d = a + GridN;

                    // Two consistently oriented triangles per cell, sharing diagonal a-c.
                    RasterizeTriangle(a, b, c);
                    RasterizeTriangle(a, c, d);
                }
            }

            output.Lock();
            try
            {
                IntPtr backBuffer = output.BackBuffer;
                int stride = output.BackBufferStride;
                int rowBytes = width * 4;
                if (stride == rowBytes)
                {
                    Marshal.Copy(destination, 0, backBuffer, destination.Length);
                }
                else
                {
                    long baseAddress = backBuffer.ToInt64();
                    for (int y = 0; y < height; y++)
                    {
                        Marshal.Copy(destination, y * width, new IntPtr(baseAddress + (long)y * stride), width);
                    }
                }

                output.AddDirtyRect(new Int32Rect(0, 0, width, height));
            }
            finally
            {
                output.Unlock();
            }
        }

        private void RasterizeTriangle(int ia, int ib, int ic)
        {
            double x0 = warpedX[ia];
            double y0 = warpedY[ia];
            double x1 = warpedX[ib];
            double y1 = warpedY[ib];
            double x2 = warpedX[ic];
            double y2 = warpedY[ic];

            // With screen-down coordinates the cell corners a,b,c,d keep positive orientation.
            double area = (x1 - x0) * (y2 - y0) - (y1 - y0) * (x2 - x0);
            if (!(area > MinArea))
            {
                return;
            }

            double invArea = 1.0 / area;
            double minX = x0;
            double maxX = x0;
            double minY = y0;
            double maxY = y0;
            if (x1 < minX) minX = x1;
            if (x2 < minX) minX = x2;
            if (x1 > maxX) maxX = x1;
            if (x2 > maxX) maxX = x2;
            if (y1 < minY) minY = y1;
            if (y2 < minY) minY = y2;
            if (y1 > maxY) maxY = y1;
            if (y2 > maxY) maxY = y2;

            // Pixel centers are at (px + 0.5, py + 0.5); this box is a conservative superset.
            int px0 = (int)Math.Floor(minX);
            int px1 = (int)Math.Floor(maxX);
            int py0 = (int)Math.Floor(minY);
            int py1 = (int)Math.Floor(maxY);
            if (px0 < 0) px0 = 0;
            if (py0 < 0) py0 = 0;
            if (px1 >= width) px1 = width - 1;
            if (py1 >= height) py1 = height - 1;
            if (px0 > px1 || py0 > py1)
            {
                return;
            }

            // Barycentric weights w0,w1,w2 (w2 = 1 - w0 - w1) are affine in pixel coordinates.
            double dw0dx = (y1 - y2) * invArea;
            double dw0dy = (x2 - x1) * invArea;
            double dw1dx = (y2 - y0) * invArea;
            double dw1dy = (x0 - x2) * invArea;

            double startX = px0 + 0.5;
            double startY = py0 + 0.5;
            double w0Row = ((x1 * y2 - y1 * x2) + (y1 - y2) * startX + (x2 - x1) * startY) * invArea;
            double w1Row = ((x2 * y0 - y2 * x0) + (y2 - y0) * startX + (x0 - x2) * startY) * invArea;

            double r0x = restX[ia];
            double r0y = restY[ia];
            double r1x = restX[ib];
            double r1y = restY[ib];
            double r2x = restX[ic];
            double r2y = restY[ic];
            double dsx0 = r0x - r2x;
            double dsx1 = r1x - r2x;
            double dsy0 = r0y - r2y;
            double dsy1 = r1y - r2y;

            for (int py = py0; py <= py1; py++)
            {
                double w0 = w0Row;
                double w1 = w1Row;
                int offset = py * width + px0;
                for (int px = px0; px <= px1; px++, offset++)
                {
                    double w2 = 1.0 - w0 - w1;
                    // Inclusive coverage keeps shared edges covered by both neighbours (no cracks).
                    if (w0 >= -EdgeEpsilon && w1 >= -EdgeEpsilon && w2 >= -EdgeEpsilon)
                    {
                        double sx = r2x + w0 * dsx0 + w1 * dsx1;
                        double sy = r2y + w0 * dsy0 + w1 * dsy1;
                        destination[offset] = SampleBilinear(sx, sy);
                    }

                    w0 += dw0dx;
                    w1 += dw1dx;
                }

                w0Row += dw0dy;
                w1Row += dw1dy;
            }
        }

        private int SampleBilinear(double sx, double sy)
        {
            // Source pixel centers are at (i + 0.5, j + 0.5). Sampling stays inside the
            // source rectangle; at its rim, texel centers are clamped (edge-extended).
            double u = sx - 0.5;
            double v = sy - 0.5;
            double maxU = width - 1.0;
            double maxV = height - 1.0;
            if (u <= 0.0)
            {
                u = 0.0;
            }
            else if (u >= maxU)
            {
                u = maxU;
            }

            if (v <= 0.0)
            {
                v = 0.0;
            }
            else if (v >= maxV)
            {
                v = maxV;
            }

            int ix = (int)u;
            int iy = (int)v;
            int fx = (int)((u - ix) * FracScale + 0.5);
            int fy = (int)((v - iy) * FracScale + 0.5);
            if (fx == FracOne)
            {
                fx = 0;
                ix++;
            }

            if (fy == FracOne)
            {
                fy = 0;
                iy++;
            }

            int p = (iy + 1) * paddedStride + (ix + 1);
            int c00 = paddedSource[p];
            int c10 = paddedSource[p + 1];
            int c01 = paddedSource[p + paddedStride];
            int c11 = paddedSource[p + paddedStride + 1];

            int b = BlendChannel(c00 & 0xFF, c10 & 0xFF, c01 & 0xFF, c11 & 0xFF, fx, fy);
            int g = BlendChannel((c00 >> 8) & 0xFF, (c10 >> 8) & 0xFF, (c01 >> 8) & 0xFF, (c11 >> 8) & 0xFF, fx, fy);
            int r = BlendChannel((c00 >> 16) & 0xFF, (c10 >> 16) & 0xFF, (c01 >> 16) & 0xFF, (c11 >> 16) & 0xFF, fx, fy);
            int a = BlendChannel((c00 >> 24) & 0xFF, (c10 >> 24) & 0xFF, (c01 >> 24) & 0xFF, (c11 >> 24) & 0xFF, fx, fy);
            return (a << 24) | (r << 16) | (g << 8) | b;
        }

        private static int BlendChannel(int c00, int c10, int c01, int c11, int fx, int fy)
        {
            long top = (long)c00 * (FracOne - fx) + (long)c10 * fx;
            long bottom = (long)c01 * (FracOne - fx) + (long)c11 * fx;
            long result = (top * (FracOne - fy) + bottom * fy + 2147483648L) >> 32;
            return (int)result;
        }
    }
}
