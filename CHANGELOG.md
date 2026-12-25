# 更新要点（CHANGELOG）

## 开源（v1.52 源码包）
- 以 **GPL-3.0-or-later**（copyleft / 传染性开源）发布；版权行 `Copyright (c) 2026 Steel_Cry & DeepSeek-V4.1-Flash-1214`；补充说明见 `NOTICE.md`。
- 附带开源源码包（`src/`、`mod/`、`art/`、`assets/`、`lang/`、`build.ps1`、README、LICENSE、NOTICE、CHANGELOG）。

## v1.52
- patch.exe / 窗口图标：立绘**头部裁切再像素化**（36×36 格、24 色；16~256 多尺寸 ico）。
- 左下角立绘：**100px 宽**（5-bit 色深 + Bayer 4×4 抖动、4× 最近邻放大）；透明底直接浮在帮助栏。
- 图标与立绘不再使用「原版游戏图标 / 圆角白卡」方案。

## v1.51
- 立绘改为游戏内 dither 滤镜风的像素化（备选 A）；图标改为「立绘头部像素化」，不再照抄原版游戏图标。

## v1.50
- 新透明底立绘（元宝 AI，RGBA）可用；抹掉右下角淡白水印；透明图直接浮在帮助栏（去掉圆角卡）。

## v1.49
- 程序图标 / 标题栏图标临时改为原版游戏图标（裁剪 + 锐化）；v1.51 起改为自绘像素头像。

## v1.48
- 帮助栏左下角加入小狼娘立绘（悬停：小狼娘，由DeepSeek扮演）+ 标题栏 / exe 图标；README 写来源。

## v1.46 – v1.47
- 界面英文（T2：主界面可见文案；报错弹窗 / 引擎校验提示 / ToolTip 仍中文）。
- 外置语言文件 `lang\zh.txt` / `lang\en.txt`；左下角 `Language:` 下拉（统一英文名 Chinese (Simplified) / English）；
  切换后「重启本工具生效」；可自行添加语言（缺行回退中文）。
- 焦距下拉加宽避免截字；帮助栏链接改短。

## v1.45 及之前（主线）
- **v1.45**：截图隐藏 HUD 再修（`_photo_shot_busy` 防 Shift 续命把 HUD 又弹回来）→ 截图彻底干净。
- **v1.43**：圆形转场椭圆修正（`trans_circular` shader 的 `screen_width/height` 用 viewport 可见尺寸）。
- **v1.42**：浮层适配（stage_ash 滤镜缝、地图边界黑幕转场）；选关改为弹窗（44 关，`start_stage` 一次有效）；
  Shift 按住时保持 HUD。
- **v1.41**：选关 B 方案（`mod.ini` 的 `start_stage` → 进游戏后 `change_stage`，走原版切关）。
- **v1.40**：切回拍照模式后 HUD 信号重复连接修复。
- **v1.39**：`R` 只重置 FOV，不再把滚转归零。
- **v1.37**：右上角键位提示重排（Reset Zoom / Exposure / Slow Move / Zoom）；滚转 90°/s（Shift 45°/s，潜行再 ×0.5）；
  焦距显示下拉只留 diag / horiz / vert（默认 diag）；移除旧「不启用焦距显示」。
- **v1.36**：曝光补偿 EV（`;` / `'`，±4.0，1/3 档；`tonemap_exposure × 2^EV`）；`【 】` 画幅键；Shift 静步（1/4 速）。
- **v1.34–1.35**：R 提示挪到右上角（文字左 / 键帽右）；`Reset Zoom`；滚转轴控制。
- 更早：宽屏画幅（16:9 / 4:3 / 16:10 / 3:2 / 21:9 / 65:24 / 32:9）、自定义分辨率与画幅列表、
  垂直像素渲染分辨率 + 超采样、焦距显示 / 换算、取景辅助（三分线 / 水平仪）、截图隐藏 HUD、
  键盘提示、选关、工具界面（WPF）等。
