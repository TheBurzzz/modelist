# Modelist simgesi: kalemle çizilip kapanan zincir halkası.
# Çalıştır: python3 simge.py <çıktı klasörü>   (pip install cairocffi)
import math, struct, sys, io, os
import cairocffi as cairo

S = 1024
UST, ALT = '#1BB9B1', '#0A6672'          # zemin geçişi (petrol)
SARI, SARI_KOYU, TAHTA, UC, SILGI = '#FFD25E', '#F0AE2B', '#FFF0D2', '#0B3A42', '#FF9C8C'

def renk(h, a=1.0):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (a,)

def yuvarlak(c, x, y, w, h, r):
    c.new_sub_path()
    c.arc(x + w - r, y + r, r, -math.pi / 2, 0)
    c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi)
    c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi)
    c.close_path()

def kalem(c, x, y, aci, boy, en, zemin, sade):
    """Ucu (x, y) noktasında duran kalem; çevresinde halkadan ayıran, zemin renginde ince bir boşluk."""
    def yer(): c.save(); c.translate(x, y); c.rotate(aci)
    koni = en * 1.12
    def dis(ek):
        c.new_path(); c.move_to(-ek * 1.5, 0); c.line_to(koni, -en / 2 - ek)
        c.arc(boy - en * 0.24, -en / 2 + en * 0.24, en * 0.24 + ek, -math.pi / 2, 0)
        c.arc(boy - en * 0.24, en / 2 - en * 0.24, en * 0.24 + ek, 0, math.pi / 2)
        c.line_to(koni, en / 2 + ek); c.close_path()
    yer(); dis(en * 0.26); c.restore(); c.set_source(zemin); c.fill()
    yer(); dis(0); c.save(); c.clip()
    def dik(x0, y0, w, h, r): c.rectangle(x0, y0, w, h); c.set_source_rgba(*renk(r)); c.fill()
    dik(0, -en, boy, 2 * en, SARI)
    if not sade: dik(0, en * 0.18, boy, en, SARI_KOYU)
    dik(boy - en * 0.60, -en, en, 2 * en, SILGI)
    for oran, r in ((1.0, TAHTA), (0.44, UC)):
        c.move_to(0, 0); c.line_to(koni * oran, -en / 2 * oran - 1); c.line_to(koni * oran, en / 2 * oran + 1); c.close_path()
        c.set_source_rgba(*renk(r)); c.fill()
    c.restore(); c.restore()

def ciz(sade):
    im = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c = cairo.Context(im); d = math.radians
    g = cairo.LinearGradient(0, 0, S * 0.22, S); g.add_color_stop_rgba(0, *renk(UST)); g.add_color_stop_rgba(1, *renk(ALT))
    yuvarlak(c, 0, 0, S, S, S * 0.235); c.set_source(g); c.fill()
    yuvarlak(c, 0, 0, S, S, S * 0.235); c.clip()
    cx, cy, r = S * 0.425, S * 0.580, S * (0.262 if sade else 0.265)
    w = S * (0.135 if sade else 0.112)
    c.set_line_width(w)
    c.new_path(); c.arc(cx, cy, r, 0, 2 * math.pi); c.set_source_rgba(1, 1, 1, 0.26); c.stroke()
    # Halka saat 4 yönünden başlar, kalemin ucunda biter.
    uc = d(-43)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.new_path(); c.arc(cx, cy, r, d(24), d(200)); c.set_source_rgba(1, 1, 1, 1); c.stroke()
    c.set_line_cap(cairo.LINE_CAP_BUTT)
    c.new_path(); c.arc(cx, cy, r, d(198), uc + 2 * math.pi); c.stroke()
    ux, uy = cx + r * math.cos(uc), cy + r * math.sin(uc)
    kalem(c, ux + S * 0.004, uy + S * 0.034, d(-47), S * (0.40 if sade else 0.415), S * (0.190 if sade else 0.155), g, sade)
    return im

def kucult(im, n):
    # 2'nin katlarıyla inip sonda son boyuta geçer (cairo'nun BEST süzgeci tek adımda bu oranı iyi örnekler)
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, n, n); c = cairo.Context(s); c.scale(n / S, n / S)
    p = cairo.SurfacePattern(im); p.set_filter(cairo.FILTER_BEST); c.set_source(p); c.paint()
    return s

def png(s):
    b = io.BytesIO(); s.write_to_png(b); return b.getvalue()

def dib(s, n):
    """16-48 px için sıkıştırmasız BMP: eski Windows bileşenleri küçük boyda PNG okumaz."""
    ham = bytes(s.get_data()); st = s.get_stride(); sat = []
    for y in range(n - 1, -1, -1):
        row = bytearray()
        for x in range(n):
            b, g, r, a = ham[y * st + 4 * x:y * st + 4 * x + 4]
            if a: b, g, r = (min(255, round(v * 255 / a)) for v in (b, g, r))
            row += bytes((b, g, r, a))
        sat.append(bytes(row))
    maske = bytes(((n + 31) // 32) * 4 * n)
    return struct.pack('<IiiHHIIiiII', 40, n, n * 2, 1, 32, 0, 0, 0, 0, 0, 0) + b''.join(sat) + maske

if __name__ == '__main__':
    k = sys.argv[1] if len(sys.argv) > 1 else '.'
    buyuk, sade = ciz(False), ciz(True)
    parca = []
    for n in (16, 20, 24, 32, 40, 48, 64, 128, 256):
        s = kucult(sade if n <= 32 else buyuk, n)
        parca.append((n, png(s) if n >= 64 else dib(s, n)))
    bas = struct.pack('<HHH', 0, 1, len(parca)); yer = 6 + 16 * len(parca); giris = b''; veri = b''
    for n, v in parca:
        giris += struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(v), yer + len(veri)); veri += v
    open(os.path.join(k, 'simge.ico'), 'wb').write(bas + giris + veri)
    open(os.path.join(k, 'logo.png'), 'wb').write(png(kucult(buyuk, 256)))
