import math
import os

from PIL import Image, ImageDraw

S = 1024
BLUE = (0, 103, 192, 255)
img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

# rounded-square background
d.rounded_rectangle([0, 0, S - 1, S - 1], radius=210, fill=BLUE)

cx = cy = S / 2.0
teeth = 8
r_base = 300.0
r_tip = 352.0
half_base = 0.30
half_tip = 0.16

for k in range(teeth):
    a = 2 * math.pi * k / teeth - math.pi / 2
    pts = []
    for sign in (-1, 1):
        aa = a + sign * half_base
        pts.append((cx + r_base * math.cos(aa), cy + r_base * math.sin(aa)))
    for sign in (1, -1):
        aa = a + sign * half_tip
        pts.append((cx + r_tip * math.cos(aa), cy + r_tip * math.sin(aa)))
    d.polygon(pts, fill=(255, 255, 255, 255))

d.ellipse([cx - r_base, cy - r_base, cx + r_base, cy + r_base], fill=(255, 255, 255, 255))
# white ring
d.ellipse([cx - 300, cy - 300, cx + 300, cy + 300], fill=(255, 255, 255, 255))
# punch hole
hole = 118
d.ellipse([cx - hole, cy - hole, cx + hole, cy + hole], fill=(0, 103, 192, 255))
# inner accent ring for depth
d.ellipse([cx - hole - 34, cy - hole - 34, cx + hole + 34, cy + hole + 34], outline=(0, 103, 192, 90), width=10)

out_dir = os.path.dirname(os.path.abspath(__file__))
sizes = [(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (24, 24), (16, 16)]
base = img.resize((256, 256), Image.LANCZOS)
base.save(os.path.join(out_dir, "app.ico"), format="ICO", sizes=sizes)
print("ico written")
