using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.7 — ALTA RESOLUCIÓN: si el arma tiene icono en la forja, en la mano sale ese mismo
    ///  dibujo; si no, se pasa a limpio el de letras (<see cref="PixelInk"/>). Ocupan lo mismo que
    ///  antes y se agarran por el mismo sitio, así que nada del juego cambia de medida.
    /// </summary>
    public static partial class WeaponArt
    {
        private static Dictionary<string, Task<(IconForge.Pic pic, float w, float h)>> hands;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void PreloadHands()
        {
            cache.Clear(); refined.Clear(); forging.Clear(); forged.Clear();
            ordering = true;   // 0.99.30: lo que hace falta nada más empezar, lo primero de la cola
            try { BarrelBody(); CrateBox(); MedBox(); } finally { ordering = false; }
            hands = new Dictionary<string, Task<(IconForge.Pic pic, float w, float h)>>();
            foreach (var key in WeaponIcons.Hands.Keys) { var k = key; hands[k] = Task.Run(() => WeaponIcons.BakeHand(k)); }
            PreloadRest();
        }

        // Lo demás (balas, bichos, helicóptero, gusano…) también se hornea en segundo plano: hacerlo
        // al usarlo por primera vez daba un tirón en plena partida. Se llama a cada dibujo en modo
        // «apuntar»: no crea nada, solo deja encargado su horneado.
        private static bool ordering;
        private static readonly Dictionary<string, Task<IconForge.Pic>> refined = new();
        private static readonly Dictionary<string, Task<(Color32[] px, int side)>> forging = new();

        private static void PreloadRest()
        {
            ordering = true;
            try
            {
                foreach (var m in typeof(WeaponArt).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (m.ReturnType != typeof(Sprite)) continue;
                    var ps = m.GetParameters();
                    if (ps.Length > 1) continue;
                    if (ps.Length == 0) Order(m, null);
                    else if (ps[0].ParameterType == typeof(bool)) { Order(m, false); Order(m, true); }
                    else if (ps[0].ParameterType == typeof(int)) for (int i = 0; i < 4; i++) Order(m, i);
                }
                for (int left = 0; left < 5; left++) for (int state = 0; state < 4; state++) LimpetBody(left, state);   // las que se ven en una partida
            }
            finally { ordering = false; }
        }

        private static void Order(MethodInfo m, object arg)
        {
            try { m.Invoke(null, arg == null ? null : new[] { arg }); }
            catch (TargetInvocationException) { }   // usa el dibujo para algo más: se hará al pedirlo
        }

        private static void OrderRefine(string key, string[] rows)
        {
            if (refined.ContainsKey(key) || WeaponIcons.Hands.ContainsKey(key) || !Refinable(rows)) return;
            refined[key] = Task.Run(() => PixelInk.Refine(rows, Col, Glows));
        }

        private static void OrderForge(string key, Func<IconForge> draw)
        {
            if (!forging.ContainsKey(key)) forging[key] = Task.Run(() => { var f = draw(); return (f.Bake(), f.Px); });
        }

        private static bool Refinable(string[] rows)
        {
            int w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            return Mathf.Min(w, rows.Length) >= 5;   // gotas y chispas: demasiado pequeñas
        }

        /// <summary>Recoge un encargo. Si el juego ha tenido que esperarlo, queda apuntado en el registro.</summary>
        private static T Collect<T>(Dictionary<string, Task<T>> from, string key, Func<T> now)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            T r;
            if (from != null && from.TryGetValue(key, out var job)) { r = job.Status < TaskStatus.Running ? now() : job.Result; from.Remove(key); }   // 0.99.29: si aún está en la cola, se hace ya; esperar su turno costaba más de un segundo
            else r = now();
            if (sw.ElapsedMilliseconds > 15) Debug.Log($"[Armas] «{key}» ha hecho esperar {sw.ElapsedMilliseconds} ms");
            return r;
        }

        private static Sprite Fine(string key, Vector2 pivotPx, float ppu, string[] rows)
        {
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            if (WeaponIcons.Hands.ContainsKey(key))
            {
                var b = Collect(hands, key, () => WeaponIcons.BakeHand(key));
                float s = WeaponIcons.HandScale(key, w, h, b.w, b.h);
                return Finish(key, b.pic, new Vector2(pivotPx.x / w, pivotPx.y / h), ppu * IconForge.Q / s);
            }
            if (!Refinable(rows)) return null;
            var pic = Collect(refined, key, () => PixelInk.Refine(rows, Col, Glows));
            const int p = PixelInk.Pad;
            return Finish(key, pic, new Vector2((pivotPx.x + p) / (w + p * 2), (pivotPx.y + p) / (h + p * 2)), ppu * PixelInk.Q);
        }

        private static Sprite Finish(string key, IconForge.Pic pic, Vector2 pivot, float ppu)
        {
            var tex = new Texture2D(pic.w, pic.h, TextureFormat.RGBA32, true) { name = "arma_" + key, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(pic.px);
            tex.Apply(true);
            var s = Sprite.Create(tex, new Rect(0, 0, pic.w, pic.h), pivot, ppu, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }
    }
}
