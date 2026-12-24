"""Monta el tráiler con las tomas de AutoTest/Trailer (papel "trailer" del juego).
   python tools/trailer/montar.py salida.mp4        necesita: numpy, Pillow, imageio-ffmpeg
   Los cortes van a compás de la "Polka del obús" (160 pulsos: un compás = 1,5 s)."""
import sys, os, subprocess, numpy as np
from concurrent.futures import ThreadPoolExecutor
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import imageio_ffmpeg
FF = imageio_ffmpeg.get_ffmpeg_exe()
RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
T = os.path.join(RAIZ, 'AutoTest', 'Trailer'); FNT = os.path.join(RAIZ, 'Assets', 'Resources', 'Fonts')
W, H, FPS, SR = 1920, 1080, 60, 48000
FLASH = 3.70   # segundo del fogonazo en la toma "moab"
# toma, desde, dura, rótulo, volumen
PLAN = [
 ('yunque',   0.00, 4.0, None, 1.0),
 ('LOGO',     0.00, 1.5, None, 1.0),
 ('grupo',    0.60, 1.5, 'RATAS.', .8),
 ('bazuca',   0.62, 1.5, 'CON ARMAS.', 1.0),
 ('bate',     0.04, 1.5, None, 1.6),
 ('escopeta', 0.22, 1.5, None, 1.0),
 ('dinamita', 0.62, 1.5, 'CON DEMASIADAS ARMAS.', 1.0),
 ('heli',     0.45, 1.5, None, 1.0),
 ('gusano',   0.35, 4.5, 'TODO SE ROMPE.', 1.4),
 ('lava',     1.00, 1.5, 'TODO QUEMA.', 1.2),
 ('tornado',  0.20, 3.0, 'TODO VUELA.', 1.3),
 ('geiser',   0.70, 1.5, None, 1.0),
 ('ropa',     0.00, 3.0, 'Y VAN MONÍSIMAS.', .6),
 ('moab',     1.40, 7.3, None, 1.1),
 ('FINAL',    0.00, 4.0, None, 1.0),
 ('fin',      1.50, 2.5, None, 1.6),
]
INI = np.cumsum([0] + [p[2] for p in PLAN]).tolist(); TOTAL = INI[-1]
def F(n, s): return ImageFont.truetype(os.path.join(FNT, n), s)
BLACK, TYPE = 'BlackOpsOne-Regular.ttf', 'SpecialElite-Regular.ttf'

def rotulo(txt, size, font=BLACK, fill=(255, 250, 240), edge=(27, 26, 36), chapa=None):
    f = F(font, size); b = ImageDraw.Draw(Image.new('L', (1, 1))).textbbox((0, 0), txt, font=f)
    p = size // 3 + 14; im = Image.new('RGBA', (b[2] - b[0] + 2 * p, b[3] - b[1] + 2 * p)); d = ImageDraw.Draw(im)
    if chapa: d.rectangle((0, 0, im.width, im.height), fill=chapa); d.text((p - b[0], p - b[1]), txt, font=f, fill=fill); return im
    o = (p - b[0], p - b[1]); s = max(5, size // 16)
    d.text((o[0], o[1] + s * 1.6), txt, font=f, fill=edge, stroke_width=s, stroke_fill=edge)
    d.text(o, txt, font=f, fill=fill, stroke_width=s, stroke_fill=edge); return im

def pegar(a, im, cx, cy, k=1.0, alpha=1.0):
    if k != 1: im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.BILINEAR)
    x, y = int(cx - im.width / 2), int(cy - im.height / 2)
    x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + im.width), min(H, y + im.height)
    if x1 <= x0 or y1 <= y0 or alpha <= 0: return
    s = np.asarray(im)[y0 - y:y1 - y, x0 - x:x1 - x].astype(np.float32); m = s[..., 3:] / 255 * alpha
    a[y0:y1, x0:x1] = (a[y0:y1, x0:x1] * (1 - m) + s[..., :3] * m).astype(np.uint8)

def golpe(t, t0=0.0):   # escala de un rótulo que cae de golpe
    u = max(0.0, min(1.0, (t - t0) / 0.13)); return 1 + 1.4 * (1 - u) ** 2 + 0.05 * np.exp(-max(0, t - t0 - .13) * 14) * np.sin((t - t0) * 60)

def foto(toma, seg):
    r = subprocess.run([FF, '-loglevel', 'error', '-ss', f'{seg:.3f}', '-i', f'{T}/{toma}/{toma}.mp4', '-frames:v', '1', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], capture_output=True).stdout
    return np.frombuffer(r, np.uint8).reshape(H, W, 3)

def tramo(k, tmp):
    toma, ini, dur, txt, _ = PLAN[k]; n = round((INI[k] + dur) * FPS) - round(INI[k] * FPS)
    out = os.path.join(tmp, f'{k:02d}.mp4')
    enc = subprocess.Popen([FF, '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-', '-c:v', 'libx264', '-preset', 'fast', '-crf', '15', '-pix_fmt', 'yuv420p',
        '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-vf', 'scale=out_color_matrix=bt709', '-threads', '3', out], stdin=subprocess.PIPE)
    carta = toma in ('LOGO', 'FINAL')
    if carta:
        base = foto('yunque', 3.98) if toma == 'LOGO' else foto('moab', 1.40 + 7.28)
        im = Image.fromarray(base).filter(ImageFilter.GaussianBlur(6)); base = (np.asarray(im) * (0.34 if toma == 'LOGO' else 0.42)).astype(np.uint8)
        logo = rotulo('RATMS', 400 if toma == 'LOGO' else 330, fill=(226, 74, 44)); lema = rotulo('¡Ni un queso atrás!', 74, TYPE)
        colegas = rotulo('Juega con tus colegas, en casa u online', 58, TYPE)
        web = rotulo('chemon-fox.itch.io/ratms', 58, fill=(27, 26, 36), chapa=(255, 210, 63))
    else:
        dec = subprocess.Popen([FF, '-loglevel', 'fatal', '-ss', f'{ini:.4f}', '-i', f'{T}/{toma}/{toma}.mp4', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE)
        cart = (rotulo(txt, 104, chapa=(216, 52, 43)) if toma == 'ropa' else rotulo(txt, 118)) if txt else None; a = None
    for i in range(n):
        t = i / FPS
        if carta:
            a = base.copy()
            if toma == 'LOGO':
                pegar(a, logo, W / 2, 470, golpe(t)); pegar(a, lema, W / 2, 760, golpe(t, .75), 1.0 if t >= .75 else 0)
            else:
                pegar(a, logo, W / 2, 360, golpe(t)); pegar(a, lema, W / 2, 610, golpe(t, .75), 1.0 if t >= .75 else 0)
                pegar(a, colegas, W / 2, 745, 1, min(1, max(0, (t - 1.5) * 5))); pegar(a, web, W / 2, 885, golpe(t, 1.875), 1.0 if t >= 1.875 else 0)
        else:
            raw = dec.stdout.read(W * H * 3)
            if len(raw) == W * H * 3: a = np.frombuffer(raw, np.uint8).reshape(H, W, 3).copy()
            elif a is None: raise SystemExit(f'{toma}: sin imagen')
            if cart is not None:
                fin = min(dur, 2.4); al = 1.0 if t < fin - .12 or dur <= 1.5 else max(0, (fin - t) / .12)
                pegar(a, cart, W / 2, 930, golpe(t, .04), al if t >= .04 else 0)
            if toma == 'moab' and ini + t >= FLASH:
                u = ini + t - FLASH - .16; f = 1.0 if u <= 0 else max(0, 1 - u / 1.5) ** 1.6
                if f > 0: a = (a * (1 - f) + np.array([255, 252, 242]) * f).astype(np.uint8)
            if toma == 'fin' and 0.55 <= t: pegar(a, FRASE, W / 2 + 250, 330, golpe(t, .55) if t < .8 else 1)
        if toma == 'fin' and dur - t < .25: a = (a * max(0, (dur - t) / .25)).astype(np.uint8)
        enc.stdin.write(a.tobytes())
    enc.stdin.close(); enc.wait()
    if not carta: dec.stdout.close(); dec.kill(); dec.wait()
    return out

def bocadillo(txt):
    f = F(TYPE, 62); b = ImageDraw.Draw(Image.new('L', (1, 1))).textbbox((0, 0), txt, font=f); w, h = b[2] - b[0] + 80, b[3] - b[1] + 64
    im = Image.new('RGBA', (w, h + 40)); d = ImageDraw.Draw(im); e, p = (27, 26, 36), (255, 247, 224)
    d.rectangle((0, 0, w - 1, h), fill=e); d.polygon([(50, h), (130, h), (40, h + 38)], fill=e)
    d.rectangle((7, 7, w - 8, h - 7), fill=p); d.polygon([(64, h - 8), (112, h - 8), (54, h + 20)], fill=p)
    d.text((40 - b[0], 32 - b[1]), txt, font=f, fill=e); return im
FRASE = bocadillo('...¿queda queso?')

def wav(f):
    d = open(f, 'rb').read(); ch = int.from_bytes(d[22:24], 'little'); sr = int.from_bytes(d[24:28], 'little')
    a = np.frombuffer(d[44:], '<f4').reshape(-1, ch).astype(np.float64)
    if sr != SR: x = np.arange(int(len(a) * SR / sr)) * sr / SR; a = np.stack([np.interp(x, np.arange(len(a)), a[:, c]) for c in range(ch)], 1)
    return a if ch == 2 else np.repeat(a, 2, 1)

def sonido(tmp):
    n = int(TOTAL * SR); fx = np.zeros((n, 2)); mu = np.zeros((n, 2))
    def poner(dst, a, t, vol, ent=.004, sal=.05):
        a = a.copy() * vol; e, s = int(ent * SR), int(sal * SR)
        a[:e] *= np.linspace(0, 1, e)[:, None]; a[-s:] *= np.linspace(1, 0, s)[:, None]
        i = int(t * SR); m = min(len(a), n - i); dst[i:i + m] += a[:m]
    for k, (toma, ini, dur, _, vol) in enumerate(PLAN):
        if toma in ('LOGO', 'FINAL'): continue
        a = wav(f'{T}/{toma}/{toma}.wav'); cola = .35 if toma not in ('ropa', 'moab') else .05   # las explosiones se oyen un poco más allá del corte
        poner(fx, a[int(ini * SR):int((ini + dur + cola) * SR)], INI[k], vol * 5.0, sal=cola)
    boom = wav(f'{T}/dinamita/dinamita.wav'); poner(fx, boom[int(1.22 * SR):int(3.2 * SR)], INI[1], 3.2, sal=.8)
    m = wav(f'{T}/musica/musica_2.wav'); fuera = INI[[p[0] for p in PLAN].index('moab')]
    poner(mu, m[:int((fuera - 4) * SR)], 4.0, .62, sal=.03)
    poner(mu, m[int(51 * SR):], INI[[p[0] for p in PLAN].index('FINAL')], .70, sal=.3)
    env = np.abs(fx).max(1); w = int(.02 * SR); env = env[:len(env) // w * w].reshape(-1, w).max(1); s = 0; g = []
    for e in env: s = max(e, s * .90); g.append(1 - .45 * min(1, s))
    mu *= np.interp(np.arange(n), np.arange(len(g)) * w + w / 2, g)[:, None]
    x = fx + mu; x = np.tanh(x * 1.5) * .93
    import wave
    with wave.open(os.path.join(tmp, 'mezcla.wav'), 'wb') as f:
        f.setnchannels(2); f.setsampwidth(2); f.setframerate(SR); f.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())

if __name__ == '__main__':
    sal = sys.argv[1]; tmp = os.path.join(T, '_montaje'); os.makedirs(tmp, exist_ok=True)
    with ThreadPoolExecutor(6) as ex:
        s = ex.submit(sonido, tmp); v = list(ex.map(lambda k: tramo(k, tmp), range(len(PLAN)))); s.result()
    open(os.path.join(tmp, 'lista.txt'), 'w').write(''.join(f"file '{os.path.basename(p)}'\n" for p in v))
    subprocess.run([FF, '-y', '-loglevel', 'error', '-f', 'concat', '-i', os.path.join(tmp, 'lista.txt'), '-i', os.path.join(tmp, 'mezcla.wav'), '-c:v', 'copy', '-c:a', 'aac', '-b:a', '256k',
        '-af', 'loudnorm=I=-14:TP=-1.5:LRA=11', '-ar', '48000', '-shortest', '-movflags', '+faststart', sal], check=True)
    print(f'{sal}: {TOTAL:.1f} s · {os.path.getsize(sal) / 1e6:.0f} MB')
