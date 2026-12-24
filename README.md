# Rear View Camera

See what comes from behind, and dodge it. A small live window sits under your minimap, and holding one key shows the view behind you on the whole screen. Your character keeps facing forward.

## Features
- **Small window** under the minimap, with a toggle key or while you hold it.
- **Full-screen rear view** while a second key is held.
- Moves below the status effects, or sits behind or on top of them.
- Hidden in the inventory, menus and loading screens. The keys do nothing while you type.
- Uses the picture settings of your game camera, and rises over an animal that stands right behind you.
- If N or J is already taken by another mod or the game, Home or End is used for that session and a message says so.
- Renders nothing while it is hidden.

## Keys

| Action | Key | Gamepad |
|---|---|---|
| Small window | N | LT + LB + X |
| Full-screen rear view (hold) | J | LT + LB + B |

## Settings
Press **F6** and pick Rear View Camera, or edit `BepInEx/config/com.kydldev.RearViewCamera.cfg`. Changes apply at once.

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | The whole mod |
| SmallCameraKeyMode | Toggle | Toggle or Hold |
| Height | 450 | Height of the small window in pixels (360 to 540) |
| OffsetX, OffsetY | 0 | Moves the small window |
| StatusEffects | Under | Under, Behind or OnTop of the status effects |
| DistanceBehind, HeightOffset | 0.65, 0 | Place of the rear camera in metres |
| FieldOfView | 75 | 40 to 110 degrees |
| UpdateFPS | 15 | Pictures per second (5 to 60); more is smoother and costs more |
| MirrorImage | false | Flips the picture like a car mirror |
| DebugLog / Enable | false | Detailed log lines for bug reports |

The keys and gamepad buttons are in the Controls section.

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Only you need it, on any server, together with KydlCore. If the server has it too, both need the same version.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
