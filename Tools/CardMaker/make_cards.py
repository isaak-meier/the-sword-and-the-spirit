# Draws the faces of the mage's cards into one picture, five across and four down, in the order of Sim.STAR to Sim.GALE without the two old spells,
# then the back. There is room for 19 cards. Usage: python3 make_cards.py CardFaces.png     Needs Pillow and numpy.
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
W, H, S = 512, 682, 2
F = '/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf'; F2 = '/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf'
INK = {'d': ((255, 205, 92), (255, 112, 48), (58, 22, 48)), 's': ((205, 160, 255), (120, 84, 220), (32, 22, 66)), 'm': ((132, 246, 206), (40, 170, 170), (12, 42, 62))}
CARDS = [('Star', 'd', 'A quick bolt.\nGood, cheap, honest.'), ('Lance', 'd', 'Light, there at once.\nWants a steady hand.'), ('Comet', 'd', 'Slow to fall.\nHard to forget.'),
         ('Pillar', 's', 'Hold, and look up:\nas tall as you dare.'), ('Wall', 's', 'Hold, and draw it\nas long as you like.'), ('Quake', 's', 'Trips whoever stands.\nJump, or fall.'), ('Boulder', 's', 'Flies where you look.\nClick to drop it.'),
         ('Swordsman', 'm', 'Small. Brave.\nVery close to you.'), ('Bowman', 'm', 'Keeps his distance.\nRarely misses twice.'), ('Bird', 'm', 'Circles, screams,\nand dives.'), ('Quicksand', 's', 'It has hands.\nThey like legs.'), ('Air Shield', 's', 'Front and top.\nMind your back.'), None]
def P(cx, cy, r, a): return (cx + r * math.cos(a), cy + r * math.sin(a))
def glow(im, draw, blur, k=1.0):
    g = Image.new('RGBA', im.size, (0, 0, 0, 0)); draw(ImageDraw.Draw(g)); b = np.asarray(g.filter(ImageFilter.GaussianBlur(blur * S)), float); a = np.asarray(im, float); al = b[..., 3:4] / 255 * k; a[..., :3] = 255 - (255 - a[..., :3]) * (1 - b[..., :3] / 255 * np.clip(al * 1.6, 0, 1)); return Image.fromarray(np.clip(a, 0, 255).astype('uint8'), 'RGBA')
def sigil(d, cx, cy, r, c, n, w):
    for q in (1.0, 0.92, 0.52): d.ellipse([cx - r * q, cy - r * q, cx + r * q, cy + r * q], outline=c, width=w)
    pts = [P(cx, cy, r * 0.92, -math.pi / 2 + i * 2 * math.pi / n) for i in range(n)]
    for i in range(n): d.line([pts[i], pts[(i + 2) % n]], fill=c, width=w)
    for i in range(36): a = i * math.pi / 18; d.line([P(cx, cy, r * 0.94, a), P(cx, cy, r * (0.985 if i % 3 else 1.05), a)], fill=c, width=w)
def star(cx, cy, r, k, n, t=-math.pi / 2): return [P(cx, cy, r if i % 2 == 0 else r * k, t + i * math.pi / n) for i in range(n * 2)]
def ghost(d, cx, cy, s, lit, mid, dark):
    body = [P(0, 0, 1, a * math.pi / 180) for a in range(180, 361, 10)]; pts = [(cx + x * s, cy + y * s * 1.05) for x, y in body] + [(cx + s * 1.02, cy + s * 0.75), (cx + s * 0.62, cy + s * 0.55), (cx + s * 0.25, cy + s * 0.95), (cx - s * 0.18, cy + s * 0.60), (cx - s * 0.60, cy + s * 0.98), (cx - s * 1.02, cy + s * 0.62)]
    for q in (-1, 1): d.polygon([(cx + q * s * 0.88, cy - s * 0.35), (cx + q * s * 0.80, cy - s * 1.42), (cx + q * s * 0.30, cy - s * 0.92)], fill=lit)
    d.polygon(pts, fill=lit); d.polygon([(cx - s * 1.0, cy)] + [(cx - s * 0.55, cy + s * 0.2), (cx - s * 0.18, cy + s * 0.60), (cx - s * 0.60, cy + s * 0.98), (cx - s * 1.02, cy + s * 0.62)], fill=mid)
    for q in (-1, 1): d.ellipse([cx + q * s * 0.38 - s * 0.13, cy - s * 0.22, cx + q * s * 0.38 + s * 0.13, cy + s * 0.14], fill=dark); d.ellipse([cx + q * s * 0.38 - s * 0.02, cy - s * 0.17, cx + q * s * 0.38 + s * 0.07, cy - s * 0.06], fill=(255, 255, 255, 255))
    d.line([(cx - s * 0.62, cy - s * 0.42), (cx - s * 0.24, cy - s * 0.28)], fill=dark, width=int(s * 0.08)); d.line([(cx + s * 0.62, cy - s * 0.42), (cx + s * 0.24, cy - s * 0.28)], fill=dark, width=int(s * 0.08))
def rock(d, x, y, w, h, lit, mid, dark, seed=0):
    r = random.Random(seed); j = lambda k: r.uniform(-k, k) * w; d.polygon([(x + j(.05), y + j(.05)), (x + w + j(.05), y + j(.04)), (x + w + j(.04), y + h), (x + j(.04), y + h)], fill=mid); d.polygon([(x, y), (x + w * .42, y), (x + w * .36, y + h), (x, y + h)], fill=lit); d.polygon([(x + w * .8, y), (x + w, y), (x + w, y + h), (x + w * .74, y + h)], fill=dark)
    d.polygon([(x - w * .16, y + h * .02), (x + w * 1.16, y + h * .02), (x + w * 1.08, y - w * .26), (x - w * .08, y - w * .26)], fill=lit)
def card(i):
    im = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 255)); w, h = im.size; spec = CARDS[i]; key = spec[1] if spec else 's'; lit, mid, dark = INK[key]; gold, bronze = (246, 205, 116), (150, 98, 70)
    yy, xx = np.mgrid[0:h, 0:w].astype(float); cx, cy = w / 2, h * 0.43; r = np.hypot(xx - cx, (yy - cy) * 0.9) / (w * 0.72); k = np.clip(1 - r, 0, 1)[..., None] ** 1.5; rng = np.random.default_rng(i); n = np.asarray(Image.fromarray(rng.integers(0, 255, (14, 10), dtype='uint8')).resize((w, h), Image.BICUBIC), float)[..., None] / 255 - .5
    base = np.array(dark, float) * (0.62 + 0.25 * n) + (np.array(mid, float) * 0.85 - np.array(dark)) * k * (0.9 + 0.7 * n); a = np.asarray(im).copy(); a[..., :3] = np.clip(base, 0, 255); im = Image.fromarray(a, 'RGBA'); u = S; L = lit + (255,); M_ = mid + (255,); D = dark + (255,)
    im = glow(im, lambda d: sigil(d, cx, cy, 178 * u, lit + (120,), 5 if key == 'd' else 6 if key == 's' else 7, 3 * u), 2, .55)
    if spec is None:
        im = glow(im, lambda d: sigil(d, cx, h / 2, 200 * u, gold + (255,), 7, 5 * u), 5, 1); d = ImageDraw.Draw(im); sigil(d, cx, h / 2, 200 * u, gold + (255,), 7, 3 * u); d.polygon(star(cx, h / 2, 86 * u, .35, 8), fill=gold + (255,))
    else:
        name = spec[0]; white = (255, 252, 240, 255)
        def art(d):
            if name == 'Star': d.line([(cx - 150 * u, cy - 150 * u), (cx, cy)], fill=L, width=34 * u); d.polygon(star(cx + 14 * u, cy + 14 * u, 132 * u, .36, 5, -1.2), fill=L); d.polygon(star(cx + 14 * u, cy + 14 * u, 78 * u, .42, 5, -1.2), fill=white)
            if name == 'Lance': 
                A, B = (cx + 118 * u, cy - 178 * u), (cx - 74 * u, cy + 128 * u); nx, ny = .84, .54
                for q, c in ((30, M_), (17, L), (7, white)): d.polygon([A, (B[0] + nx * q * u, B[1] + ny * q * u), (B[0] - 26 * u, B[1] + 42 * u), (B[0] - nx * q * u, B[1] - ny * q * u)], fill=c)
                d.polygon(star(B[0] - 10 * u, B[1] + 14 * u, 84 * u, .22, 6), fill=L); d.polygon(star(B[0] - 10 * u, B[1] + 14 * u, 40 * u, .3, 6), fill=white)
            if name == 'Comet':
                for q, c in ((1.0, (214, 62, 40, 255)), (.76, (255, 128, 44, 255)), (.50, L)): d.polygon([(cx + 165 * u, cy - 195 * u), (cx - 48 * u + 102 * q * u, cy + 98 * u), (cx - 66 * u, cy + 108 * u), (cx - 74 * u, cy + 52 * u - 104 * q * u + 40 * u)], fill=c)
                d.ellipse([cx - 146 * u, cy - 8 * u, cx + 14 * u, cy + 152 * u], fill=(255, 128, 44, 255)); d.ellipse([cx - 130 * u, cy + 8 * u, cx - 2 * u, cy + 136 * u], fill=(110, 46, 62, 255)); d.ellipse([cx - 122 * u, cy + 14 * u, cx - 34 * u, cy + 100 * u], fill=(196, 92, 72, 255)); d.ellipse([cx - 84 * u, cy + 74 * u, cx - 52 * u, cy + 104 * u], fill=(84, 34, 56, 255))
            ST = ((236, 168, 122, 255), (190, 112, 96, 255), (112, 62, 88, 255))
            if name == 'Pillar':
                rock(d, cx - 46 * u, cy - 128 * u, 92 * u, 288 * u, *ST, seed=2)
                for q in range(4): d.line([(cx - 46 * u, cy - 68 * u + q * 62 * u), (cx + 46 * u, cy - 62 * u + q * 62 * u)], fill=ST[2], width=5 * u)
                d.polygon([(cx + 100 * u, cy - 170 * u), (cx + 132 * u, cy - 116 * u), (cx + 110 * u, cy - 116 * u), (cx + 110 * u, cy + 60 * u), (cx + 90 * u, cy + 60 * u), (cx + 90 * u, cy - 116 * u), (cx + 68 * u, cy - 116 * u)], fill=L)
            if name == 'Wall':
                for q in range(5): rock(d, cx - 176 * u + q * 72 * u, cy - (30 + 20 * q) * u, 58 * u, (128 + 20 * q + 9 * q) * u, *ST, seed=q)
            if name == 'Quake':
                d.polygon([(cx - 184 * u, cy + 40 * u), (cx - 30 * u, cy + 12 * u), (cx - 64 * u, cy + 150 * u), (cx - 150 * u, cy + 130 * u)], fill=ST[1]); d.polygon([(cx + 184 * u, cy + 30 * u), (cx + 26 * u, cy + 14 * u), (cx - 8 * u, cy + 160 * u), (cx + 150 * u, cy + 132 * u)], fill=ST[1])
                d.polygon([(cx - 184 * u, cy + 40 * u), (cx - 30 * u, cy + 12 * u), (cx - 40 * u, cy - 14 * u), (cx - 150 * u, cy + 4 * u)], fill=ST[0]); d.polygon([(cx + 184 * u, cy + 30 * u), (cx + 26 * u, cy + 14 * u), (cx + 30 * u, cy - 14 * u), (cx + 150 * u, cy)], fill=ST[0])
                d.polygon([(cx, cy - 178 * u), (cx + 40 * u, cy - 70 * u), (cx + 12 * u, cy - 62 * u), (cx + 44 * u, cy + 34 * u), (cx - 34 * u, cy + 168 * u), (cx - 6 * u, cy + 40 * u), (cx - 36 * u, cy + 30 * u), (cx - 14 * u, cy - 58 * u), (cx - 40 * u, cy - 64 * u)], fill=L)
                for q, (a, b, s) in enumerate(((-110, -70, 34), (92, -104, 28), (140, -46, 20), (-60, -130, 20))): d.polygon(star(cx + a * u, cy + b * u, s * u, .8, 3, q), fill=ST[q % 2])
            if name == 'Boulder':
                for q in (-1, 0, 1): d.line([(cx - 184 * u, cy + (88 + q * 44) * u), (cx - 60 * u, cy + (30 + q * 44) * u)], fill=L, width=(12 - 4 * abs(q)) * u)
                pts = [P(cx + 28 * u, cy - 6 * u, (116 + 14 * math.sin(q * 2.3)) * u, q * math.pi / 5) for q in range(10)]; d.polygon(pts, fill=ST[1]); d.polygon([pts[q] for q in (5, 6, 7, 8)] + [(cx + 40 * u, cy - 26 * u), (cx - 20 * u, cy + 10 * u)], fill=ST[0]); d.polygon([pts[q] for q in (0, 1, 2, 3)] + [(cx + 10 * u, cy + 44 * u), (cx + 66 * u, cy + 20 * u)], fill=ST[2])
            if name == 'Quicksand':
                SA, SB, SC = (250, 212, 146, 255), (214, 150, 98, 255), (122, 68, 84, 255); d.ellipse([cx - 190 * u, cy + 52 * u, cx + 190 * u, cy + 176 * u], fill=SC)
                for q in range(6): k = 1 - q * .165; ox = (q % 2) * 10 - 5; d.ellipse([cx - 180 * k * u + ox * u, cy + (114 - 56 * k) * u, cx + 180 * k * u + ox * u, cy + (114 + 56 * k) * u], fill=(SA, SB)[q % 2])
                def arm(x, y, lean, tall, size):
                    pts = []
                    for t in range(13): v = t / 12; pts.append((x + (lean * v * v + 16 * math.sin(v * 3.1)) * u, y - tall * v * u))
                    for t in range(12): w0 = (27 - 13 * t / 11) * size * u; X, Y = pts[t]; X2, Y2 = pts[t + 1]; d.line([(X, Y), (X2, Y2)], fill=SB, width=int(w0 * 2)); d.ellipse([X2 - w0, Y2 - w0, X2 + w0, Y2 + w0], fill=SB); d.line([(X - w0 * .4, Y), (X2 - w0 * .4, Y2)], fill=SA, width=int(w0 * .8))
                    X, Y = pts[-1]; d.ellipse([X - 26 * size * u, Y - 24 * size * u, X + 26 * size * u, Y + 26 * size * u], fill=SA)
                    d.ellipse([X - 34 * size * u, Y - 40 * size * u, X + 34 * size * u, Y + 26 * size * u], fill=SA)
                    for f in range(5):
                        a = math.radians((-196, -122, -97, -72, -46)[f]); l = (34, 44, 50, 46, 36)[f]; m = P(X, Y - 8 * size * u, l * size * u, a); e = P(m[0], m[1], (26, 32, 34, 32, 26)[f] * size * u, a + (.5, .25, .35, .5, .7)[f]); r = 10.5 * size * u; d.line([(X, Y - 8 * size * u), m, e], fill=SA, width=int(2 * r), joint='curve')
                        for q in (m, e): d.ellipse([q[0] - r, q[1] - r, q[0] + r, q[1] + r], fill=SA)
                arm(cx - 104 * u, cy + 112 * u, -34, 168, .82); arm(cx + 112 * u, cy + 116 * u, 40, 150, .78); arm(cx - 4 * u, cy + 140 * u, 12, 252, 1.12)
            if name == 'Air Shield':
                W1, W2 = (206, 244, 255, 255), (120, 196, 240, 255)
                for q in range(6):
                    k = 1 - q * .15; rx, ry = 176 * k * u, 196 * k * u; ox = 26 * q * u * .5; d.arc([cx - rx + ox, cy + 92 * u - ry, cx + rx + ox, cy + 92 * u + ry], 176 + q * 5, 318 - q * 9, fill=(W1, W2)[q % 2], width=int((18 - 2 * q) * u))
                    ex, ey = cx + ox + rx * math.cos(math.radians(318 - q * 9)), cy + 92 * u + ry * math.sin(math.radians(318 - q * 9)); c0 = (24 - 2 * q) * u; d.arc([ex - c0 * .2, ey - c0 * .3, ex + c0 * 2, ey + c0 * 1.9], 200, 470, fill=(W1, W2)[q % 2], width=int((11 - q) * u))
                for q, (a, b, l) in enumerate(((-196, 128, 150), (-150, 158, 120), (-60, 142, 170))): d.line([(cx + a * u, cy + b * u), (cx + (a + l) * u, cy + (b - 6) * u)], fill=W1 if q % 2 else W2, width=9 * u)
                gx, gy = cx + 56 * u, cy + 96 * u; d.ellipse([gx - 17 * u, gy - 76 * u, gx + 17 * u, gy - 42 * u], fill=white); d.polygon([(gx - 22 * u, gy - 38 * u), (gx + 22 * u, gy - 38 * u), (gx + 30 * u, gy + 40 * u), (gx - 28 * u, gy + 40 * u)], fill=white); d.line([(gx - 20 * u, gy - 26 * u), (gx - 74 * u, gy - 62 * u)], fill=gold + (255,), width=8 * u)
            GH = (L, M_, D)
            if name == 'Swordsman':
                d.polygon([(cx + 58 * u, cy + 66 * u), (cx + 82 * u, cy + 72 * u), (cx + 168 * u, cy - 158 * u), (cx + 140 * u, cy - 134 * u)], fill=(232, 242, 255, 255)); d.polygon([(cx + 82 * u, cy + 72 * u), (cx + 168 * u, cy - 158 * u), (cx + 96 * u, cy + 40 * u)], fill=(150, 170, 220, 255)); d.line([(cx + 34 * u, cy + 50 * u), (cx + 116 * u, cy + 82 * u)], fill=gold + (255,), width=16 * u); d.line([(cx + 70 * u, cy + 68 * u), (cx + 52 * u, cy + 112 * u)], fill=bronze + (255,), width=16 * u); ghost(d, cx - 34 * u, cy + 26 * u, 88 * u, *GH)
            if name == 'Bowman':
                ghost(d, cx - 30 * u, cy + 26 * u, 88 * u, *GH); d.arc([cx - 40 * u, cy - 148 * u, cx + 156 * u, cy + 158 * u], -78, 78, fill=(196, 104, 74, 255), width=17 * u); d.line([(cx + 78 * u, cy - 146 * u), (cx + 30 * u, cy + 6 * u), (cx + 78 * u, cy + 156 * u)], fill=white, width=4 * u); d.line([(cx + 30 * u, cy + 6 * u), (cx + 196 * u, cy + 6 * u)], fill=gold + (255,), width=8 * u); d.polygon([(cx + 222 * u, cy + 6 * u), (cx + 186 * u, cy - 14 * u), (cx + 186 * u, cy + 26 * u)], fill=white)
            if name == 'Bird':
                for q in (-1, 1): d.polygon([(cx + q * 40 * u, cy + 20 * u), (cx + q * 120 * u, cy - 126 * u), (cx + q * 200 * u, cy - 150 * u), (cx + q * 176 * u, cy - 92 * u), (cx + q * 188 * u, cy - 70 * u), (cx + q * 152 * u, cy - 40 * u), (cx + q * 156 * u, cy - 12 * u), (cx + q * 112 * u, cy + 8 * u), (cx + q * 104 * u, cy + 38 * u)], fill=M_); d.polygon([(cx + q * 40 * u, cy + 20 * u), (cx + q * 120 * u, cy - 126 * u), (cx + q * 200 * u, cy - 150 * u), (cx + q * 118 * u, cy - 58 * u)], fill=L)
                ghost(d, cx, cy + 30 * u, 74 * u, *GH); d.polygon([(cx - 15 * u, cy + 42 * u), (cx + 15 * u, cy + 42 * u), (cx, cy + 74 * u)], fill=gold + (255,))
        im = glow(im, art, 26, .9); im = glow(im, art, 9, .5); art(ImageDraw.Draw(im)); d = ImageDraw.Draw(im)
        d.polygon([(26 * u, h - 214 * u), (w - 26 * u, h - 214 * u), (w - 46 * u, h - 178 * u), (w - 26 * u, h - 142 * u), (26 * u, h - 142 * u), (46 * u, h - 178 * u)], fill=dark + (255,)); d.line([(26 * u, h - 214 * u), (w - 26 * u, h - 214 * u)], fill=gold + (255,), width=4 * u); d.line([(26 * u, h - 142 * u), (w - 26 * u, h - 142 * u)], fill=gold + (255,), width=4 * u)
        f = ImageFont.truetype(F, 58 * u if len(name) < 8 else 52 * u); d.text((cx, h - 180 * u), name, font=f, fill=(255, 246, 222, 255), anchor='mm'); f = ImageFont.truetype(F2, 28 * u); d.multiline_text((cx, h - 84 * u), spec[2], font=f, fill=(232, 224, 246, 255), anchor='mm', align='center', spacing=6 * u)
    d = ImageDraw.Draw(im); d.rounded_rectangle([5 * u, 5 * u, w - 6 * u, h - 6 * u], 40 * u, outline=bronze + (255,), width=20 * u); d.rounded_rectangle([9 * u, 9 * u, w - 10 * u, h - 10 * u], 37 * u, outline=gold + (255,), width=8 * u); d.rounded_rectangle([24 * u, 24 * u, w - 25 * u, h - 25 * u], 24 * u, outline=lit + (255,), width=3 * u)
    for x, y in ((26, 26), (W - 26, 26), (26, H - 26), (W - 26, H - 26)): d.polygon(star(x * u, y * u, 26 * u, .45, 4), fill=gold + (255,)); d.ellipse([(x - 6) * u, (y - 6) * u, (x + 6) * u, (y + 6) * u], fill=lit + (255,))
    return im.resize((W, H), Image.LANCZOS)
sheet = Image.new('RGBA', (2048, 2048), (0, 0, 0, 255))
for i in range(len(CARDS)): x0, x1, y0 = round((i % 5) * 409.6), round((i % 5 + 1) * 409.6), (i // 5) * 512; sheet.paste(card(i).resize((x1 - x0, 512), Image.LANCZOS), (x0, y0))
sheet.save(sys.argv[1], optimize=True)
