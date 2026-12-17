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
                double ribbon = Math.Sin(Tau*(u + v)) + 0.42*Math.Sin(Tau*(3*u - 2*v));
                double px = u * Grid + 0.32*ribbon + 0.06*Math.Sin(Tau*(6*v - 2*u));
                double py = v * Grid + 0.21 * Math.Cos(Tau * (3*u - v));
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
                double dome = Smooth(edge / 0.46);
                double seam = 1 - Smooth(edge / 0.095);
                // Longitudinal fibres and soft cellular borders. All phases tile.
                double fibre = Math.Sin(Tau*(27*u + 2*v + 0.8*ribbon)) *
                               Math.Cos(Tau*(13*u - v + 0.7*ribbon));
                double streak = Math.Cos(Tau*(11*u - v + 0.47*ribbon));
                double film = Math.Sin(Tau*(57*u + 5*v + 2*ribbon));
                double light = (0.91 + 0.068*dome - 0.060*seam + (dy - dx)*0.064 +
                               0.013*fibre + 0.014*streak + 0.006*film) * tone;
                double nx = dx + angle * (0.18 + dy * 0.6), ny = dy - angle * 0.18;
                double nucleus = Math.Exp(-(nx*nx*72 + ny*ny*24)) * dome;
                double vein = Math.Sin(Tau*(7*u + 3*v)) * Math.Sin(Tau*(2*u - v));
                int k = (y * Size + x) * 3;
                rgb[k]   = Channel(228*light - 25*nucleus + 7*vein);
                rgb[k+1] = Channel(165*light - 36*nucleus + 10*vein);
                rgb[k+2] = Channel(153*light - 15*nucleus + 8*vein);
            }
            return rgb;
        }
    }
}
