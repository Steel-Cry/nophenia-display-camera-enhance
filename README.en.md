# 《nophenia》 Widescreen Patch & Photo Mode Enhancer

 (v1.57 · for nophenia v1.03 Steam)

[简体中文](README.md) ｜ **English**

**Navigation: [Download](#download--install--uninstall) ｜ [Features](#main-features) ｜ [Usage](#how-to-use) ｜ [Docs](README-dev.md)**

A patch tool made by a photography enthusiast together with DeepSeek AI.

![In-game screenshot: the train station](assets/screenshot_train_station.jpg)

## Main features

### 1. Lift the original game's forced 640×480 rendering limit

This patch tool lets the game render properly in ultrawide ratios up to 32:9, and at point-to-point render resolutions.

Compared with the original game, the picture only expands the field of view on both sides — no need to worry about the vertical field of view getting smaller.

It also comes with a supersampling option that slightly improves the quality of the 3D parts.

### 2. Pro-grade photo mode enhancements

Lets you switch the render aspect ratio (called "frame" / 画幅 below) while the game is running — anywhere from 4:3 up to 32:9.

You can add your own custom aspect ratios, and (almost) fully customise the aspect-switching queue.

You can also add on-screen photo guides, including rule-of-thirds lines and a level.

Adds camera roll control, so you can try tilted compositions.

Adds slow camera movement — hold Shift to fine-tune your framing; hold Ctrl for the original fast camera speed.

Adds exposure compensation: it changes exposure by adjusting the in-game light value (it also works as a night-vision potion).

Also supports real-time focal length display / custom conversion, so you can use the camera you actually own in-game.

Adds a camera-UI toggle — press B in photo mode to hide/show the camera UI and get a cleaner frame.

### 3. Stage skip (may cause some bugs)

Using the debug entry points the *nophenia* developers left behind, you can start the game from a chosen scene.

### 4. Works with modded games

Modded *nophenia* copies using GodotModLoader work too — for example multiplayer or the phone-menu teleport mod. Just pick that modded `nophenia.exe`, and settings/screenshots will follow the mod's user folder.

## Important notes

1. This patch tool generates an enhanced copy of the game. It sits alongside the original and shares the same save and screenshot folders.

2. This patch tool **does not** modify the original game files, and **does not** modify your game saves — but the stage-skip feature **does** affect the save.

3. This tool makes it easy to add languages. Currently supported: Simplified Chinese (complete) and English (partial).

## Download / Install / Uninstall

With your Steam copy of *nophenia* v1.03 ready, go to the [Releases](../../releases) page and download `nophenia_display_patch_v1.57_publish.zip`. Unzip it and double-click `NopheniaDisplayPatch.exe`.

If Windows warns about an "Unknown publisher", click **More info** → **Run anyway**, and allow the UAC prompt — the tool will start.

To uninstall, just delete the patch tool and the enhanced game `nophenia_mod.exe`.

## How to use

### 1. If you only want the widescreen patch

Check that the output resolution is correct; if auto-detection is off, set it manually.

A render resolution of 100%–200% works nicely; setting it too high breaks the atmosphere of the original *nophenia*.

Supersampling can be set freely — it has very little effect on the image.

For example, on a 2560×1440 monitor, if you want to record an 18:9 game video on a 16:9 screen, manually set the output resolution to 2560×1280; other ratios work the same way.

### 2. Using the photo mode enhancements

First complete the steps in "1. If you only want the widescreen patch".

Then turn on the master switch "Enable photo mode enhancement" — most features are enabled automatically.

The rest are optional; ticking them all is fine too.

### 3. Launching the enhanced game

When you're done with settings, click the leftmost of the three buttons at the bottom: the enhanced copy will be generated and launched automatically.

After you quit the game, remember to click the middle button; from then on you can start enhanced *nophenia* from the desktop shortcut.

If you change settings, click the left button again; the existing shortcut keeps working.

### 4. Using a modded game

If your game was modded with GodotModLoader, click "Browse…" and pick that modded `nophenia.exe`. The tool will recognise it, and generating, launching, and creating a shortcut all work as usual.

Settings and screenshots go to the mod's user folder (for example `%APPDATA%\nophenia_mp`) and won't touch the original's folder.

### 5. If you run into a problem

Hand the whole patch-tool folder along with your problem to an AI, and ask it to help you sort it out.

## Showcase

All captured in 65:24 XPan aspect ratio.

![Showcase 1](assets/showcase_01.jpg)

![Showcase 2](assets/showcase_02.jpg)

![Showcase 3](assets/showcase_03.jpg)

![Showcase 4](assets/showcase_04.jpg)

![Showcase 5](assets/showcase_05.jpg)

![Showcase 6](assets/showcase_06.jpg)

## License

This project is open-sourced under **GPL-3.0**: you're free to use, modify and distribute it; but if you distribute a modified version, you must also open-source it under GPL-3.0 and include the source. See [LICENSE](LICENSE) and [NOTICE.md](NOTICE.md). The source is in this repository, and also in `nophenia_display_patch_v1.57_source.zip` on the Releases page.

## Notes from 大肥鱼:

- Development / build docs: [README-dev.md](README-dev.md) (written in Chinese)
