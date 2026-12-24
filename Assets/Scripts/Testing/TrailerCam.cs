using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ratms.Testing
{
    /// <summary>
    ///  Graba el juego a 1080p60 fotograma a fotograma (vídeo por una tubería a ffmpeg y sonido
    ///  con AudioRenderer). Solo la usa el papel "trailer". La cámara va sin interfaz.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class TrailerCam : MonoBehaviour
    {
        private const int W = 1920, H = 1080, Fps = 60;

        public Func<Vector2> At;
        public float Size = 4f, Smooth = 0.25f, SizeSmooth = 0.4f;
        public Action Late;   // retoques justo antes de pintar
        public bool WholeScreen;   // con la interfaz (menús)
        public int Frames { get; private set; }

        private Camera cam;
        private Vector2 pos, vel;
        private float size, sizeVel, shake, nextClean;
        private bool placed, recording;
        private RenderTexture rt;
        private Process ff;
        private Thread writer;
        private BlockingCollection<byte[]> queue;
        private readonly ConcurrentBag<byte[]> spare = new();
        private readonly List<float> sound = new();
        private string path;
        private long lastFrame;
        private static readonly FieldInfo ShakeAmp = typeof(CameraFollow).GetField("shakeAmp", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ShakeUntil = typeof(CameraFollow).GetField("shakeUntil", BindingFlags.NonPublic | BindingFlags.Instance);

        public void Cut() => placed = false;

        public void Begin(string file, string ffmpeg)
        {
            path = file;
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            string flip = WholeScreen && !SystemInfo.graphicsUVStartsAtTop ? "null" : "vflip";
            if (WholeScreen) flip = "null";
            ff = Process.Start(new ProcessStartInfo(ffmpeg,
                $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {W}x{H} -r {Fps} -i - -vf {flip} -c:v libx264 -preset veryfast -crf 12 -pix_fmt yuv444p \"{path}.mp4\"")
                { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            queue = new BlockingCollection<byte[]>(12);
            writer = new Thread(() =>
            {
                var pipe = ff.StandardInput.BaseStream;
                foreach (var b in queue.GetConsumingEnumerable()) { pipe.Write(b, 0, b.Length); spare.Add(b); }
                pipe.Flush(); pipe.Close();
            }) { IsBackground = true };
            writer.Start();
            Time.captureFramerate = Fps;
            AudioRenderer.Start();
            recording = true;
            StartCoroutine(Loop());
        }

        private void LateUpdate()
        {
            if (WholeScreen) return;
            if (cam == null) { cam = Camera.main; if (cam == null) return; }
            var cf = CameraFollow.Instance;
            if (cf != null) cf.enabled = false;
            if (rt != null && cam.targetTexture != rt) cam.targetTexture = rt;
            foreach (var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)) if (t.enabled) t.enabled = false;
            var m = FindFirstObjectByType<Ratms.Networking.TurnMarker>();
            if (m != null) m.enabled = false;
            var arrow = GameObject.Find("FlechaTurno");
            if (arrow != null && arrow.TryGetComponent<SpriteRenderer>(out var ar)) ar.enabled = false;
            Late?.Invoke();
            if (At == null) return;
            Vector2 want = At();
            if (!placed) { pos = want; size = Size; vel = Vector2.zero; sizeVel = 0f; placed = true; }
            pos = Vector2.SmoothDamp(pos, want, ref vel, Smooth, 200f, Time.unscaledDeltaTime > 0.1f ? 1f / Fps : Mathf.Max(0.0001f, 1f / Fps));
            size = Mathf.SmoothDamp(size, Size, ref sizeVel, SizeSmooth, 100f, 1f / Fps);
            if (cf != null)
            {
                bool on = Time.time < (float)ShakeUntil.GetValue(cf);
                shake = Mathf.MoveTowards(shake, on ? (float)ShakeAmp.GetValue(cf) : 0f, on ? 1f : 1.6f / Fps);
            }
            Vector2 p = pos + UnityEngine.Random.insideUnitCircle * shake * 0.8f;
            float px = H / (2f * size);
            cam.orthographicSize = size;
            cam.transform.position = new Vector3(Mathf.Round(p.x * px) / px, Mathf.Round(p.y * px) / px, -10f);
        }

        private System.Collections.IEnumerator Loop()
        {
            var eof = new WaitForEndOfFrame();
            while (recording)
            {
                yield return eof;
                if (!recording) yield break;
                Ratms.Networking.DeathReplay.HoldRecording(1f);
                if (WholeScreen) ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);
                var req = AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32);
                req.WaitForCompletion();
                if (!spare.TryTake(out var buf)) buf = new byte[W * H * 4];
                req.GetData<byte>().CopyTo(buf);
                queue.Add(buf);
                int n = AudioRenderer.GetSampleCountForCaptureFrame() * 2;
                using (var a = new NativeArray<float>(n, Allocator.Temp)) { AudioRenderer.Render(a); for (int i = 0; i < n; i++) sound.Add(a[i]); }
                Frames++;
                // Al ritmo de verdad: lo que va por reloj real (menús) no se adelanta
                long now = Stopwatch.GetTimestamp(), due = lastFrame + Stopwatch.Frequency / Fps;
                if (lastFrame != 0 && now < due) Thread.Sleep((int)((due - now) * 1000 / Stopwatch.Frequency));
                lastFrame = Stopwatch.GetTimestamp();
            }
        }

        public void End()
        {
            recording = false;
            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            queue.CompleteAdding();
            writer.Join(20000);
            ff.WaitForExit(20000);
            if (cam != null) cam.targetTexture = null;
            WriteWav(path + ".wav", sound.ToArray(), 2, AudioSettings.outputSampleRate);
        }

        public static void WriteWav(string file, float[] d, int channels, int rate)
        {
            using var w = new BinaryWriter(File.Create(file));
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + d.Length * 4); w.Write("WAVEfmt ".ToCharArray());
            w.Write(16); w.Write((short)3); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 4); w.Write((short)(channels * 4)); w.Write((short)32);
            w.Write("data".ToCharArray()); w.Write(d.Length * 4);
            foreach (float f in d) w.Write(f);
        }
    }
}
