# NOTICE / 补充说明

（本文件是对 `LICENSE`（GPL-3.0 全文）的补充说明；如果它与 GPL 条款冲突，以 GPL 条款为准。）

## 版权
Copyright (c) 2026 Steel_Cry & DeepSeek-V4.1-Flash-1214

## 许可
本项目（`src/`、`build.ps1`、`art/make_assets.py`、文档等由本项目作者编写的部分）按
**GNU General Public License v3.0 或更新版本（GPL-3.0-or-later）** 发布，全文见 `LICENSE`。

## 不属于本项目可授权范围的内容
- **`mod/` 下的游戏脚本**（`global_game.gd`、`global_config.gd`、`freecam.gd`、`pause_menu.tscn`）
  是在 **nophenia 原版游戏脚本** 基础上修改而来，原版脚本的版权归 nophenia 原作者所有。
  本项目作者只对自己新增 / 改写的部分主张 GPL 授权。再分发这些修改版脚本前，请自行确认对原版
  素材/代码的使用是否合适。
- **美术素材**：`art/mascot_source.png` 为 **豆包 AI 生成**的绿幕底图片；`art/make_assets.py` 先 chroma key 抠掉绿幕（含绿边抑制、抹水印），
  再生成 `assets/mascot.png`、`assets/appicon.png`、`assets/app.ico`。AI 生成内容的版权 / 授权状态不明确，
  本项目仅作粉丝作品的界面装饰使用，**不在 GPL 授权范围内**；如需复用请自行判断。
- 原版游戏本体（nophenia）及其一切资源均归原作者 / 发行方所有；本项目**不包含也不分发**原版游戏文件。

## 其它
- 本项目是非官方粉丝作品，与 nophenia 原作者无关。
- 工具与生成的增强版 exe 均未签名；运行时需要管理员权限（见 `src/app.manifest`）。
