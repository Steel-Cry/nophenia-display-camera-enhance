# -*- coding: utf-8 -*-
"""从 art/mascot_source.png（绿幕底原图）重新生成 assets/ 下的素材。

流程：
  1) chroma key：绿色背景（g 明显大于 r/b）→ 透明，并做绿边抑制（把边缘的 g 压回 max(r,b) 附近）
  2) 抹掉右下角的水印（x>=900 且 y>=1740 的区域；此处只有背景/水印，没有角色）
  3) 裁到角色内容 bbox + 22px 边距
  4) assets/mascot.png  : 100px 宽、5-bit 色深 + Bayer 4x4 抖动、放大 4 倍（nearest）
  5) assets/appicon.png / app.ico : 头部裁切 (285,45,1005,765)、36×36 像素格、24 色

依赖：Python 3 + Pillow + numpy
    pip install pillow numpy
用法（在仓库根目录）：
    python art/make_assets.py
"""
import os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
SRC = os.path.join(HERE, 'mascot_source.png')
ASSETS = os.path.join(ROOT, 'assets')

im = Image.open(SRC).convert('RGB')
a = np.asarray(im).astype(float)
r, g, b = a[:, :, 0], a[:, :, 1], a[:, :, 2]
# --- chroma key (green screen) ---
gn = g - np.maximum(r, b)                      # green dominance: bg ~ 218, character ~ <= 40
alpha = np.clip((150.0 - gn) / (150.0 - 40.0), 0.0, 1.0)
g2 = np.minimum(g, np.maximum(r, b) + 6.0)     # spill suppression (removes green fringe)
rgb = np.dstack([r, g2, b])
alpha[1740:, 900:] = 0.0                       # erase watermark bottom-right
alpha[:4, :] = 0; alpha[-4:, :] = 0; alpha[:, :4] = 0; alpha[:, -4:] = 0
src2 = Image.fromarray(np.dstack([rgb, alpha * 255.0]).astype('uint8'), 'RGBA')

ys, xs = np.where(alpha > 0.06)
m = 22
box = (max(0, xs.min() - m), max(0, ys.min() - m),
       min(src2.width, xs.max() + 1 + m), min(src2.height, ys.max() + 1 + m))
cut = src2.crop(box)

# ---------------- 立绘：100px 宽 + 5-bit + Bayer 抖动 ----------------
W = 100
H = round(W * cut.height / cut.width)
sm = cut.resize((W, H), Image.LANCZOS)
sa = np.asarray(sm)
bayer = np.array([[-4, 0, -3, 1], [2, -2, 3, -1], [-3, 1, -4, 0], [3, -1, 2, -2]])
pat = np.tile(bayer, (H // 4 + 1, W // 4 + 1))[:H, :W]
rgbq = np.clip(sa[:, :, :3].astype(int) + pat[:, :, None], 0, 255)
q = np.clip(((rgbq >> 3) << 3) + 4, 0, 255)
mascot = Image.fromarray(np.dstack([q, sa[:, :, 3]]).astype('uint8'), 'RGBA').resize((W * 4, H * 4), Image.NEAREST)
os.makedirs(ASSETS, exist_ok=True)
mascot.save(os.path.join(ASSETS, 'mascot.png'), optimize=True)
print('mascot.png', mascot.size)

# ---------------- 图标：头部 36×36 格 / 24 色 ----------------
head = src2.crop((285, 45, 1005, 765))
G = 36
hh = head.resize((G, G), Image.LANCZOS)
ha = np.asarray(hh)
rgbq2 = hh.convert('RGB').quantize(colors=24, method=Image.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
al = (ha[:, :, 3] > 100).astype('uint8') * 255
pix = Image.fromarray(np.dstack([np.asarray(rgbq2), al]).astype('uint8'), 'RGBA')
up = pix.resize((256, 256), Image.NEAREST)
up.save(os.path.join(ASSETS, 'appicon.png'), optimize=True)
up.save(os.path.join(ASSETS, 'app.ico'), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
print('appicon.png / app.ico 256x256 (36 grid, 24 colors)')
