# nophenia 宽屏补丁 & 拍照模式增强工具 — 开发 / 构建说明

> 仓库首页 / 项目介绍见 [README.md](README.md)（中文，作者手写；English: [README.en.md](README.en.md)）；本文件是**开发 / 构建 / 改法 / 许可**的详细说明。
> 非官方粉丝补丁。只支持 **nophenia v1.03（Steam 版）**，不包含原版游戏文件。
> 当前版本 **v1.57** · Copyright (c) 2026 Steel_Cry & DeepSeek-V4.1-Flash-1214
> 许可证：**GPL-3.0-or-later**（全文见 `LICENSE`；补充说明见 `NOTICE.md`）

一个给 *nophenia* 做**宽屏/高分辨率** + **拍照模式增强**的小工具：读取原版 `nophenia.exe`，
在它旁边生成增强版 `nophenia_mod.exe`（原版 exe 前缀 + 重建的 PCK）。**不改原版 exe、不改存档**，
原版与增强版并存，共享存档/截图目录。

---

## 功能一览

**屏幕比例与分辨率**

- 画幅：16:9 / 4:3 / 16:10 / 3:2 / 21:9 / 65:24 / 32:9；自动检测或手动指定宽高；自定义画幅（4:3 ~ 32:9）。
- 渲染分辨率：垂直像素 480 ~ 屏幕高度（显示 `= N% 原版游戏渲染分辨率` 提示）；超采样 1.5× / 2.0×。

**拍照模式增强**（默认关闭，可整套开关）

- 自由相机：WASD 移动 + 鼠标视角 + Q/E 升降 + Shift / Ctrl 加速（原版 2.5×；增强开着时 Shift = Slow Move 慢速、Ctrl 仍加速，增强关着时两者都加速）+ Z/C/X 滚转（Shift 更慢）+ R 重置焦距 + B 切换 HUD 显示（增强开着才有效）；
- 曝光补偿 EV：`;` / `'`（±4 EV，1/3 档），可选「退出拍照模式时保持曝光补偿效果」；
- 拍照模式内 `【 / 】`（方括号）在画幅间切换；可选允许拍照模式外切换；
- 取景辅助：三分线、水平仪；右下角焦距显示（等效 135：对角线 / 水平 / 垂直）+ 换算系数（APSC 1.5、4433 0.8）；
- 截图时隐藏 HUD（干净截图）；键位提示与原版风格一致；切关 / 转场 / 浮层适配；
- 选关：「以特定关卡开始游戏」弹窗（44 关，一次启动有效，走原版切关流程）。

**工具本身**

- 界面 **简体中文 / English** —— 外置语言文件 `lang\*.txt`（可自己加语言；切换后重启生效）；`Language:` 下拉统一英文名。
- 生成并启动增强版、桌面快捷方式、指定起始关卡、自动检测游戏路径、内置说明。
- 小狼娘像素立绘（悬停显示「小狼娘，由DeepSeek扮演」）+ 像素头像图标。

---

## 目录结构

```
nophenia-display-patch/
├─ README.md                仓库首页 / 项目介绍（中文；作者手写）— 含 English 链接
├─ README.en.md             English version of the homepage
├─ README-dev.md            开发 / 构建说明（本文件）
├─ README.txt               给最终用户的使用说明（build 后会复制到 dist\）
├─ LICENSE                  GPL-3.0 全文（GNU GPL v3, 29 June 2007）
├─ NOTICE.md                补充说明（版权、原版脚本 / AI 素材范围）
├─ CHANGELOG.md             版本要点
├─ build.ps1                一键构建 → dist\
├─ src/
│   ├─ NopheniaDisplayTool.cs   工具全部源码（C# / WPF，单文件 ~119 KB）
│   └─ app.manifest             requireAdministrator + dpiAware
├─ mod/                     游戏侧源码（工具内嵌的 payload）
│   ├─ global_config.gd / global_game.gd / freecam.gd / pause_menu.tscn
│   ├─ 说明.txt
│   ├─ pck_build.py / extract_pck.py / README.md   （可选：纯脚本重建 PCK）
│   └─ README.md
├─ assets/                  mascot.png（100px 宽像素立绘）、appicon.png、app.ico、screenshot_train_station.jpg（README 游戏截图）、showcase_01~06.jpg（效果展示）
├─ lang/                    zh.txt / en.txt（界面语言）
├─ art/                     mascot_source.png（绿幕底原图，豆包 AI 生成）+ make_assets.py（chroma key 抠绿幕 → 像素化）
└─ dist/                    构建产物（build.ps1 生成，不随源码提交）
```

---

## 构建（工具）

**需要**：Windows 10 / 11 x64。**不需要** Visual Studio / .NET SDK / Python —— 系统自带的
`.NET Framework 4.x` 就带 `csc.exe` 和 WPF。

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

→ `dist\NopheniaDisplayPatch.exe` + `dist\assets\` + `dist\lang\` + `dist\README.txt`（要放在一起运行）。

`build.ps1` 实际做的就是：

```
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /platform:x64 /optimize+ ^
  /out:dist\NopheniaDisplayPatch.exe /win32manifest:src\app.manifest /win32icon:assets\app.ico ^
  /reference:%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll ^
  /reference:...\WPF\PresentationCore.dll  /reference:...\WPF\WindowsBase.dll  /reference:...\System.Xaml.dll ^
  /resource:mod\global_config.gd,payload_global_config.gd ^
  /resource:mod\global_game.gd,payload_global_game.gd ^
  /resource:mod\pause_menu.tscn,payload_pause_menu.tscn ^
  /resource:mod\freecam.gd,payload_freecam.gd ^
  src\NopheniaDisplayTool.cs
```

> `/resource:` 的资源名 `payload_*.gd` 必须保持——`PatchEngine.LoadPayloads()` 按名字读。

---

## 另一台电脑怎么用（测试）

1. 把整个 `nophenia-display-patch` 文件夹（或解压 source zip）拷到那台电脑（Windows 10/11 x64）。
2. 在该目录开 PowerShell：`powershell -ExecutionPolicy Bypass -File .\build.ps1` → `dist\NopheniaDisplayPatch.exe`。
3. 运行 `dist\NopheniaDisplayPatch.exe`（会弹 UAC：它要写 Steam 游戏目录 / `%APPDATA%\nophenia`）。
4. 工具自动找原版游戏（那台电脑要有正版 nophenia v1.03；找不到就点「浏览…」指到 `nophenia.exe`）。
5. 点「生成并启动增强版游戏」→ 生成 `nophenia_mod.exe` 并启动；之后可用「为增强版游戏创建桌面快捷方式」。

> 不需要在另一台电脑装 Python、Pillow、VS —— 那些只在「重新生成立绘/图标」「纯脚本重建 PCK」时才用。
> 如果那台电脑没有原版游戏：工具只能打开界面看设置，生成按钮会提示找不到原版 exe。

---

## 改点什么

- **加语言 / 改文案**：`lang\`。复制 `en.txt` 改名（如 `ja.txt`）→ 首行 `@name=日本語` → 其余每行 `中文原句=译文`；
  文件名（不含扩展名）= 语言代码，第一行 `@name=` 是下拉里显示的名字；`zh.txt` 只有 `@name=Chinese (Simplified)`
  （中文原文内置，无需字典）。改完**不用重建 exe**，只要把 `lang\*.txt` 放到 exe 旁的 `lang\`，重启工具即可在
  `Language:` 下拉选到。缺的行自动回退显示中文原文。注：`en.txt` 有两行 key 以 `=` 开头（`= 100% 原版游戏分辨率`、
  `= {0}% 原版游戏渲染分辨率。`），读取时按「第二个 `=`」切分。
- **改界面 / 逻辑**：`src\NopheniaDisplayTool.cs`（WPF + 补丁引擎，全部在一个文件）；改完重跑 `build.ps1`。
  界面文案多为中文原文写在代码里，运行时由 `Tr()` / `TrText()` 用语言映射覆盖；动态文案用
  `string.Format(Tr("…{0}…"), …)`。
- **改游戏侧行为**：`mod\*.gd`（或 `pause_menu.tscn`）→ 重跑 `build.ps1`（payload 打进新 exe）→ 用新工具重新「生成并启动增强版游戏」。
  如果新增/改名 payload 文件，要同步 `PatchEngine.PayloadPaths / PayloadResNames / RemovedPaths` 和 `build.ps1` 的 `/resource:` 行。
- **改立绘 / 图标**：把**绿幕底**新图放 `art\mascot_source.png`，`pip install pillow numpy` 后运行 `python art\make_assets.py`（脚本会 chroma key 抠掉绿色、抑制绿边、抹掉右下角水印，再像素化）
  （重新生成 `assets\mascot.png`、`assets\appicon.png`、`assets\app.ico`）；或直接替换 `assets\` 里的文件
  （`mascot.png` 100px 宽、`appicon.png` 256×256、`app.ico` 多尺寸）。
- **纯脚本重建增强版 exe**（不用 Windows 工具）：见 `mod\README.md`（Python 3 标准库 + 原版 exe）。

---

## 许可证与声明

本项目按 **GNU General Public License v3.0 或更新版本（GPL-3.0-or-later）** 发布 —— 全文见 `LICENSE`（GPL 官方原文，35 KB），补充说明见 `NOTICE.md`。版权：`Copyright (c) 2026 Steel_Cry & DeepSeek-V4.1-Flash-1214`。

用大白话说 GPL-3.0（「传染性」开源 / copyleft）：

- 别人可以随便**用、改、分发**（也允许商用 / 收费）；**但是**只要把修改后的版本分发出去，就必须**同样以 GPL-3.0 开源**——附上源码和 GPL 许可证，不能只发二进制、不能改完闭源。这就是「传染」。
- 分发时必须保留版权声明与许可证副本；改过的文件要注明改动；要给接收者同样的自由。
- 含专利授权条款；作者**不作担保、不担责**（按现状提供）。
- 如果只是自己私下用、不对外分发，不受「必须开源」的约束。

来源说明（详见 `NOTICE.md`）：

- `mod/` 的游戏脚本改自 nophenia 原版脚本，**原版脚本版权归 nophenia 原作者**；本项目只对新增 / 改写的部分主张 GPL。
- `art/mascot_source.png` 是 **豆包 AI 生成**的绿幕底图；`art/make_assets.py` 先 chroma key 抠掉绿幕（含绿边抑制、抹水印），再生成 `assets/mascot.png`（100px 宽、5-bit 色深 + Bayer 抖动、4× 放大）与 `assets/appicon.png` / `app.ico`（头部裁切、36×36 格、24 色）。AI 素材版权状态不明确，仅作本粉丝项目界面装饰，不在 GPL 授权范围内。
- 本项目**非官方**、与 nophenia 原作者无关；**不包含也不分发原版游戏文件**（只支持正版 v1.03 Steam 版）。
- 此前版本曾用元宝 AI 的透明底立绘（已替换）。
- 工具会写 `%APPDATA%\nophenia\`（设置/截图）与游戏目录（生成 `nophenia_mod.exe`、快捷方式），需要管理员权限（见 `src/app.manifest`）。

## 致谢 / 来源

- 原版游戏：nophenia（Steam v1.03）
- 工具 & 补丁：@Steel_Cry & DeepSeek-V4.1-Flash-1214
- 立绘原图：豆包AI（绿幕底）；抠图 / 像素化处理：本项目 `art/make_assets.py`
- 解包 / 重打包：基于 Godot 4.7.2 PCK v4 公开格式（`mod/pck_build.py`、`mod/extract_pck.py`）

---

### English (short)

**nophenia Display Patch & Photo Mode Enhancer** — an unofficial fan-made tool for *nophenia* v1.03 (Steam).
It adds widescreen / custom aspect ratios, render-resolution and supersampling options, and photo-mode extras
(free camera, EV exposure compensation, aspect switching, guides, focal-length display, clean screenshots,
a stage picker). It never modifies the original `nophenia.exe` or your saves: it verifies the original exe and
builds `nophenia_mod.exe` next to it. UI is available in Simplified Chinese and English via external
`lang\*.txt` files (add your own language without rebuilding). Source: C#/WPF in `src\NopheniaDisplayTool.cs`,
plus the four patched game scripts in `mod\`. Build with `build.ps1` on Windows 10/11 x64 — it only needs the
built-in .NET Framework 4 `csc.exe` (no SDK, no Visual Studio, no Python). License: **GPL-3.0-or-later**
(copyleft: redistributed modified versions must stay GPL-3.0 and include source; see `LICENSE` & `NOTICE.md`;
the patched game scripts remain the original author's work; mascot art is AI-generated).
Not affiliated with the original author; contains no game files.
