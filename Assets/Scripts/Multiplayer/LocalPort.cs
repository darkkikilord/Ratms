namespace Ratms.Networking
{
    /// <summary>
    ///  Puerto de las partidas en este PC (local, práctica y pruebas). Siempre 7777,
    ///  salvo que la prueba automática pida otro con <c>-autoTestPort N</c>: así se
    ///  pueden pasar varias pruebas a la vez sin que se peleen por el puerto.
    /// </summary>
    public static class LocalPort
    {
        private static ushort value;
        public static ushort Value
        {
            get
            {
                if (value != 0) return value;
                value = 7777;
                var a = System.Environment.GetCommandLineArgs();
                int i = System.Array.IndexOf(a, "-autoTestPort");
                if (i >= 0 && i < a.Length - 1 && ushort.TryParse(a[i + 1], out var p) && p > 1024) value = p;
                return value;
            }
        }
    }
}
