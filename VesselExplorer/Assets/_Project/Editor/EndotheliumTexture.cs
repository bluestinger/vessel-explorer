using System;

namespace VesselExplorer.EditorTools
{
    // Bake the cells once. At runtime the surface uses one texture lookup.
    internal static class EndotheliumTexture
    {
        internal const int Size = 512;
        const int Grid = 8;
        const double Tau = Math.PI * 2.0;

        static double Smooth(double t)
        {
            t = Math.Min(1.0, Math.Max(0.0, t));
            return t * t * (3.0 - 2.0 * t);
        }

        static byte Channel(double c) => (byte)Math.Min(255, Math.Max(0, Math.Round(c)));

        internal static byte[] Bake()
        {
            var random = new Random(118);
            var sites = new (double dx, double dy, double tone, double angle)[Grid, Grid];
            for (int j = 0; j < Grid; j++)
            for (int i = 0; i < Grid; i++)
                sites[i,j] = (0.28 + 0.44 * random.NextDouble(),
                              0.28 + 0.44 * random.NextDouble(),
                              0.93 + 0.12 * random.NextDouble(),
                              random.NextDouble() - 0.5);

            var rgb = new byte[Size * Size * 3];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                double u = (x + 0.5) / Size, v = (y + 0.5) / Size;
                double px = u * Grid + 0.18 * Math.Sin(Tau * (2*v + u)) + 0.045 * Math.Sin(Tau * (6*v - 2*u));
                double py = v * Grid + 0.11 * Math.Cos(Tau * (3*u - v));
                double best = 100, second = 100, dx = 0, dy = 0, tone = 1, angle = 0;
                int cx = (int)Math.Floor(px), cy = (int)Math.Floor(py);
                for (int j = cy - 2; j <= cy + 2; j++)
                for (int i = cx - 2; i <= cx + 2; i++)
                {
                    var site = sites[(i + Grid) % Grid, (j + Grid) % Grid];
                    double sx = px - i - site.dx, sy = py - j - site.dy;
                    double d = sx*sx + sy*sy;
                    if (d < best)
                    {
                        second = best; best = d; dx = sx; dy = sy;
                        tone = site.tone; angle = site.angle;
                    }
                    else if (d < second) second = d;
                }

                double edge = Math.Sqrt(second) - Math.Sqrt(best);
                double dome = Smooth(edge / 0.58);
                double seam = 1 - Smooth(edge / 0.080);
                double light = (0.90 + 0.10*dome - 0.12*seam + (dy - dx)*0.08) * tone;
                double nx = dx + angle * (0.18 + dy * 0.6), ny = dy - angle * 0.18;
                double nucleus = Math.Exp(-(nx*nx*52 + ny*ny*29)) * dome;
                double vein = Math.Sin(Tau*(7*u + 3*v)) * Math.Sin(Tau*(2*u - v));
                int k = (y * Size + x) * 3;
                rgb[k]   = Channel(235*light - 32*nucleus + 4*vein);
                rgb[k+1] = Channel(157*light - 40*nucleus + 6*vein);
                rgb[k+2] = Channel(141*light - 17*nucleus + 5*vein);
            }
            return rgb;
        }
    }
}
