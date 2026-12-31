# 更新要点（CHANGELOG）

## v1.57
- 修：「Slow Move（Shift 慢速）」现在受「启用拍照模式增强」总开关控制：
  - 总开关开：Shift = Slow Move（1/4 速、无惯性、Q/E 再 ×0.5），Ctrl = 原版 2.5× 加速；
  - 总开关关：恢复原版拍照相机，Shift 和 Ctrl 都是 2.5× 加速（Slow Move 不生效）。
- 只有按住 Shift（Slow Move）时才会让滚转变慢、HUD 保持显示；按住 Ctrl 加速不会误触发这些。
- 原版 Shift / Ctrl 都是加速；本次只把 Shift 在开启拍照模式增强时让给 Slow Move，Ctrl 保持原版加速。
- HUD 右上角补上「**Fast Move [Ctrl]**」提示（与「Slow Move [Shift]」并排，下面依次是 Zoom / Reset Zoom）；Ctrl 加速不再是没有提示的隐藏键。
- 新增按键 **B**：拍照模式里切换 HUD 显示/隐藏（HUD 右上角有 `Hide UI [B]` 提示）；隐藏后移动、滚转、调曝光等都不会把 HUD 弹回来，再按 B 显示（显示后 3 秒不动仍会自动隐藏）。B 只在「启用拍照模式增强」总开关打开时有效；即使原版设置里开了「拍照时隐藏界面」，按 B 也能临时显示 HUD（退出拍照模式后原设置照旧，退出时 HUD 会被隐藏）。
- 工具「拍照模式增强工具」页新增一条灰色假开关「隐藏/显示相机UI（B）」，与「缓慢移动相机（Shift）」同一行（不额外占行，避免把底部说明框挤出窗口；实际切换由游戏内 B 键完成，中英文同步）。
- 修：拍照模式 HUD 的键帽联动——Slow Move 的键帽现在只由 Shift 触发，Fast Move 的键帽只由 Ctrl 触发；按 Ctrl 不会再同时点亮 Shift 键帽（两者之前共用 `run_freecam` 的按下状态）。
- 仅游戏侧 `freecam.gd` / `global_game.gd` 有行为变化；工具界面只在「拍照模式增强工具」页多了一条 B 的假开关说明，其它功能与发布包结构不变（版本号 v1.57）。

## v1.56
- 工具支持 **mod 环境**（配合 mod manager / GodotModLoader 装的 mod，例如多人、传送菜单等）：
  - 点「浏览…」可以选**装过 mod 的 `nophenia.exe`**（mod 管理器改过图标、整文件 SHA-256 对不上的那份）。
  - 版本校验不再只认整文件 SHA-256：原版 exe 照旧；mod 版先比 **PCK 指纹**（PCK 区逐字节等于 v1.03 → 通过）；若 PCK 也被改过，则读 `project.binary` 的 `application/config/version`（须为 1.03），并核对补丁要替换的 4 个基础脚本仍是 v1.03 原版 → 通过；否则拒绝并说明原因。
  - 检测到 exe 旁有 `override.cfg`（mod 环境）时：设置与截图目录按 `override.cfg` 的 `custom_user_dir_name` 走（如 `%APPDATA%\nophenia_mp`），界面会显示「已检测到 GodotModLoader 环境 · 设置写入：…」。
  - 其余照旧：选好 mod 版 exe → 「生成并启动增强版游戏」→ 生成到 mod 目录（`nophenia_mod.exe`）并照常启动。
- 版本/提示文案同步为：`游戏版本：v1.03 + GodotModLoader ✓（整体校验通过）` / `（最小校验通过）`、`请选择 nophenia.exe（原版 / GodotModLoader版本）`、`请先选择 nophenia.exe（原版 / GodotModLoader版本）`；英文 `lang/en.txt` 同步更新。
- 修复：`lang/en.txt` 中若出现空行，读语言文件的循环会抛异常被吞掉，导致空行之后的英文词条全部不生效 → 解析器跳过空行，并清理了 en.txt 里的空行。

## v1.55
- 工具「拍照模式增强工具」页的假开关（打勾＋灰、不可点）补到 4 条：在「相机滚转轴控制（Z / C / X）」「启用曝光补偿（; / '，即分号和引号）」下面新增「缓慢移动相机（Shift）」「键位提示拓展」。
- 画幅列表滚动框高度 110 → 90，给页面底部腾出余量。
- 仅工具界面变化；游戏侧脚本与 `nophenia_mod.exe` 未改动（仍是 v1.54 那份）。

## v1.54
- 换新立绘：豆包 AI 新出的**绿幕底**图。`art/make_assets.py` 改为 chroma key 抠绿幕（含绿边抑制、抹掉右下角水印）→ 重新生成 `assets/mascot.png`（100px 宽 dither 像素风）与 `appicon.png` / `app.ico`（头部 36×36 格 / 24 色，裁切微调为 (285,45,1005,765)）；`art/mascot_source.png` 换成新绿幕原图。
- 拍照模式键位提示：
  - 左侧**所有两键行**（Q/E、Z/C、[ ]）的键帽尺寸/位置统一按原版 M/H 那一行来（左键帽=M 的宽、右键帽=H 的宽、文字起点也一致）：原版 E 因字形较窄比 H 偏左约 9px，现在也对齐；[ ] 画幅行原来显示全角「【】【】」把键帽撑大，改回半角 `[` `]`。四行键帽现在完全同尺寸齐列。
  - 右侧顺序改为 **Exposure → Slow Move → Zoom → Reset Zoom**（Reset Zoom 挪到最后一行，其余上移一行）；并让右侧四行键帽的**右边缘对齐**、且**尽量靠屏幕右边**（`_align_right_hint_rows()`：按每行键帽的实际视觉右缘算尾部对齐垫 `row_pad`，行右偏移也一并算好；`'` / `Shift` / `↕` / `R` 视觉右缘 839.4–839.7，差 ≤0.3 内容 px，距右边缘 ≈13.6，与最左侧键帽距左边缘 13.1 相当）。
- README：新增「**效果展示**」一节（6 张 65:24 Xpan 截图，`assets/showcase_01~06.jpg`；英文版同步 Showcase）；版本号 → v1.54；立绘来源改为豆包 AI（绿幕底）。
- 效果展示 01 / 02 换成新版 HUD 的截图（Exposure / Slow Move / Zoom / Reset Zoom 新顺序，键帽对齐）；全屏 2560×1440 裁掉上下黑边 → 65:24（2560×945），压到 1600×591 JPEG。

## v1.53
- 修：拍照模式下屏幕中心的原版十字准星偏左上 —— `photo_mode_layer/viewfinder` 的图标（11×13）原本以 40×40 框的**左上角**对齐（STRETCH_KEEP）→ 改为框内居中（STRETCH_KEEP_CENTERED）。各画幅通用。
- 修：圆形转场（trans_circular）在 21:9 / 65:24 / 32:9 等宽画幅下，动画结束后四角黑边仍盖着、要再等约 0.7 秒才突然消失 —— shader 的结束 `state` 写死 1.1，小于宽画幅所需的临界半径（65:24 要 ≈1.44）。现在按当前画幅计算：`_trans_circular_max()`（65:24 ≈ 1.50、21:9 ≈ 1.33、32:9 ≈ 1.91；16:9 / 4:3 仍是 1.1 不变）。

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
