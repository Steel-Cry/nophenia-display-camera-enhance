# mod/ — 游戏侧脚本源码 & 纯脚本重建（可选 / 进阶）

这里的 4 个文件就是工具在生成增强版 exe 时写进 PCK 的 payload（内嵌在工具 exe 里）：

| 文件 | 写入 PCK 的路径 |
|---|---|
| `global_config.gd` | `gdscript/global_config.gd` |
| `global_game.gd` | `gdscript/global_game.gd` |
| `freecam.gd` | `gdscript/freecam.gd` |
| `pause_menu.tscn` | `resource/pause_menu.tscn` |

`说明.txt` 是游戏目录里随增强版一起放的中文说明（工具生成时也会写一份）。

工具（`src/NopheniaDisplayTool.cs` 的 `PatchEngine.Patch`）生成 `nophenia_mod.exe` 时做的事：

1. 读原版 exe 内嵌的 PCK 目录（Godot 4.7.2 / PCK v4）；
2. 去掉 3 个原版 remap 映射：`gdscript/global_config.gd.remap`、`gdscript/global_game.gd.remap`、`gdscript/freecam.gd.remap`；
3. 把上面 4 个文件追加进 PCK（原版脚本是 `.gdc` 编译版，这里用 `.gd` 源码版覆盖）；
4. 重写 PCK，接回原版 exe 前缀，并校验原版 exe 的 SHA-256 指纹（v1.03 Steam 版，`F61B0C7F…`）。

**所以正常使用 / 另一台电脑测试都不需要这个目录** —— 用工具点「生成并启动增强版游戏」即可。
本目录主要是给审阅游戏侧代码用；下面是「不用 Windows 工具、纯脚本重建」的可选路线。

## 纯脚本重建（可选）

依赖：Python 3（只用标准库）+ 一份原版 `nophenia.exe`。

> 在 `mod\` 目录下执行（下面的 `<原版exe>` 换成你的原版路径，比如
> `D:\SteamLibrary\steamapps\common\nophenia\nophenia.exe`）

```bat
:: 1) 解出原版内嵌 PCK（约 530 MB，输出到 build\extracted）
python extract_pck.py "<原版exe>" build\extracted build\pck_index.json

:: 2) 用修改后的脚本覆盖
copy /Y global_config.gd   build\extracted\gdscript\global_config.gd
copy /Y global_game.gd     build\extracted\gdscript\global_game.gd
copy /Y freecam.gd         build\extracted\gdscript\freecam.gd
copy /Y pause_menu.tscn    build\extracted\resource\pause_menu.tscn
del build\extracted\gdscript\global_config.gd.remap
del build\extracted\gdscript\global_game.gd.remap
del build\extracted\gdscript\freecam.gd.remap

:: 3) 重新打包 PCK（文件顺序沿用原版目录顺序，新文件追加在后）
python pck_build.py build --src build\extracted --out build\mod.pck --index build\pck_index.json

:: 4) 封进原版 exe 前缀 → 增强版 exe
python pck_build.py assemble "<原版exe>" build\mod.pck build\nophenia_mod.exe
```

把 `build\nophenia_mod.exe` 放到原版游戏目录里（和 `nophenia.exe`、`steam_api64.dll` 等一起）即可运行；
或直接用工具生成（推荐，省事且行为完全一致）。

> **已验证**：按上面 4 步重建出的 `nophenia_mod.exe` 与发布版 **逐字节一致**
> （SHA-256 `F9FD2669E70878C50086E51FC9C13FC7A30848A1AFD7E4E88131CC1D883F8F14`）。
