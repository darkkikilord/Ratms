using System; using System.Drawing; using System.Drawing.Imaging; using Ratms.Networking;
/// <summary>Lámina con todos los iconos del arsenal (fuera de Unity).</summary>
public static class VisorArmas
{
    public static void Main(string[] a)
    {
        var ids = (WeaponsMenuUI.WeaponId[])Enum.GetValues(typeof(WeaponsMenuUI.WeaponId));
        int k = 4, cell = WeaponIcons.Size * k + 14, cols = 11, rows = (ids.Length + cols - 1) / cols, missing = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using (var bmp = new Bitmap(cols * cell, rows * (cell + 14)))
        using (var g = Graphics.FromImage(bmp))
        using (var font = new Font("Consolas", 9))
        {
            g.Clear(Color.FromArgb(64, 52, 38)); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            for (int i = 0; i < ids.Length; i++)
            {
                int X = i % cols * cell, Y = i / cols * (cell + 14);
                g.DrawString(ids[i].ToString(), font, Brushes.Wheat, X + 3, Y);
                var f = WeaponIcons.Draw(ids[i]);
                if (f == null) { missing++; Console.WriteLine("Sin icono: " + ids[i]); continue; }
                int n = f.Px; var px = WeaponIcons.Repainted(ids[i]) ? WeaponIcons.Framed(ids[i], out n) : f.Bake();
                using (var b = new Bitmap(n, n))
                {
                    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var c = px[y * n + x]; b.SetPixel(x, n - 1 - y, Color.FromArgb(c.a, c.r, c.g, c.b)); }
                    g.InterpolationMode = n > 160 ? System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic : System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.DrawImage(b, new Rectangle(X + 7, Y + 14, 160, 160));
                }
            }
            bmp.Save(a[0], ImageFormat.Png);
        }
        // 0.99.6: segunda lámina, con lo que sale en la partida
        var big = new[] { WeaponIcons.HeliFat(), WeaponIcons.HeliRotor(0), WeaponIcons.Moab1(), WeaponIcons.WormHead(0), WeaponIcons.WormHead(1), WeaponIcons.WormRing(), WeaponIcons.RadSign(), WeaponIcons.GluePuddle() };
        using (var bmp = new Bitmap(4 * 400, 2 * 400))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(120, 160, 190)); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            for (int i = 0; i < big.Length; i++)
            {
                var px = big[i].Bake(); int n = big[i].Px;
                using (var b = new Bitmap(n, n))
                {
                    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var c = px[y * n + x]; b.SetPixel(x, n - 1 - y, Color.FromArgb(c.a, c.r, c.g, c.b)); }
                    g.DrawImage(b, new Rectangle(i % 4 * 400 + 8, i / 4 * 400 + 8, n, n));
                }
            }
            bmp.Save(a[0].Replace(".png", "_partida.png"), ImageFormat.Png);
        }
        // 0.99.7: tercera lámina, las armas en la mano
        using (var bmp = new Bitmap(8 * 236, 7 * 190))
        using (var g = Graphics.FromImage(bmp))
        using (var font = new Font("Consolas", 9))
        {
            g.Clear(Color.FromArgb(120, 160, 190)); int i = 0;
            foreach (var key in WeaponIcons.Hands.Keys)
            {
                var pic = WeaponIcons.BakeHand(key).pic; int X = i % 8 * 236, Y = i / 8 * 190; i++;
                g.DrawString(key, font, Brushes.Black, X + 3, Y);
                using (var b = new Bitmap(pic.w, pic.h))
                {
                    for (int y = 0; y < pic.h; y++) for (int x = 0; x < pic.w; x++) { var c = pic.px[y * pic.w + x]; b.SetPixel(x, pic.h - 1 - y, Color.FromArgb(c.a, c.r, c.g, c.b)); }
                    float z = Math.Min(1f, Math.Min(224f / pic.w, 172f / pic.h)); g.InterpolationMode = z < 1f ? System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic : System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.DrawImage(b, new Rectangle(X + 6, Y + 14, (int)(pic.w * z), (int)(pic.h * z)));
                }
            }
            bmp.Save(a[0].Replace(".png", "_mano.png"), ImageFormat.Png);
        }
        Console.WriteLine($"{ids.Length - missing} iconos, {missing} sin dibujo, {sw.ElapsedMilliseconds} ms -> {a[0]}");
    }
}
