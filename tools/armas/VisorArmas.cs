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
                var px = f.Bake(); int n = f.N;
                using (var b = new Bitmap(n, n))
                {
                    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var c = px[y * n + x]; b.SetPixel(x, n - 1 - y, Color.FromArgb(c.a, c.r, c.g, c.b)); }
                    g.DrawImage(b, new Rectangle(X + 7, Y + 14, n * k, n * k));
                }
            }
            bmp.Save(a[0], ImageFormat.Png);
        }
        Console.WriteLine($"{ids.Length - missing} iconos, {missing} sin dibujo, {sw.ElapsedMilliseconds} ms -> {a[0]}");
    }
}
