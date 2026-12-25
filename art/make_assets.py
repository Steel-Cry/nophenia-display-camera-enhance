# -*- coding: utf-8 -*-
"""从 art/mascot_source.png（透明底原图）重新生成 assets/ 下的素材。

- assets/mascot.png   : 左下角立绘 —— 100px 宽、5-bit 色深 + Bayer 4x4 抖动、放大 4 倍（nearest）
- assets/appicon.png  : 程序/窗口图标（256×256）—— 头部裁切、36×36 像素格、24 色
- assets/app.ico      : 同上的多尺寸图标（16/24/32/48/64/128/256）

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

src = Image.open(SRC).convert('RGBA')
arr = np.asarray(src).copy()
# 抹掉右下角很淡的水印（只落在空白区，不影响脚）
arr[1770:, 900:, 3] = 0
src2 = Image.fromarray(arr, 'RGBA')
ys, xs = np.where(arr[:, :, 3] > 16)
m = 22
box = (max(0, xs.min() - m), max(0, ys.min() - m),
       min(src.width, xs.max() + 1 + m), min(src.height, ys.max() + 1 + m))
im = src2.crop(box)

# ---------------- 立绘：100px 宽 + 5-bit + Bayer 抖动 ----------------
W = 100
H = round(W * im.height / im.width)
sm = im.resize((W, H), Image.LANCZOS)
sa = np.asarray(sm)
bayer = np.array([[-4, 0, -3, 1], [2, -2, 3, -1], [-3, 1, -4, 0], [3, -1, 2, -2]])
pat = np.tile(bayer, (H // 4 + 1, W // 4 + 1))[:H, :W]
rgb = np.clip(sa[:, :, :3].astype(int) + pat[:, :, None], 0, 255)
q = np.clip(((rgb >> 3) << 3) + 4, 0, 255)
mascot = Image.fromarray(np.dstack([q, sa[:, :, 3]]).astype('uint8'), 'RGBA').resize((W * 4, H * 4), Image.NEAREST)
os.makedirs(ASSETS, exist_ok=True)
mascot.save(os.path.join(ASSETS, 'mascot.png'), optimize=True)
print('mascot.png', mascot.size)

# ---------------- 图标：头部 36×36 格 / 24 色 ----------------
head = src2.crop((270, 40, 970, 740))
G = 36
hh = head.resize((G, G), Image.LANCZOS)
ha = np.asarray(hh)
rgbq = hh.convert('RGB').quantize(colors=24, method=Image.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
al = (ha[:, :, 3] > 100).astype('uint8') * 255
pix = Image.fromarray(np.dstack([np.asarray(rgbq), al]).astype('uint8'), 'RGBA')
up = pix.resize((256, 256), Image.NEAREST)
up.save(os.path.join(ASSETS, 'appicon.png'), optimize=True)
up.save(os.path.join(ASSETS, 'app.ico'), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
print('appicon.png / app.ico 256x256 (36 grid, 24 colors)')
