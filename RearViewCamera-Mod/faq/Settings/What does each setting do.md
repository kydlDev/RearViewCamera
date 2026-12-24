What does each setting do?

Press **F6** to change them in the game. The names below are the ones in the config file.

**Camera**

| Setting | Default | What it does |
|---|---|---|
| DistanceBehind | 0.65 | How far behind your eyes the rear camera sits, metres (0.05 to 3). |
| HeightOffset | 0 | Raises (positive) or lowers (negative) the rear camera from eye height, metres (-1 to 1). |
| FieldOfView | 75 | Vertical field of view of the rear camera, degrees (40 to 110). |
| UpdateFPS | 15 | How many times per second the rear view is redrawn. Higher = smoother, costs more performance (5 to 60). |
| MirrorImage | false | Flips the rear view left-right, like a car mirror. |

**Controls**

| Setting | Default | What it does |
|---|---|---|
| SmallCameraKey | N | Key for the small rear-view camera under the minimap. None = no small camera. |
| SmallCameraKeyMode | Toggle | Toggle: press the key to show the small camera, press again to hide it. Hold: the small camera shows only while the key is held. |
| FullScreenKey | J | Hold this key to see behind you on the whole screen. Your character keeps facing forward. None = no full-screen view. |
| SmallCameraPad | LT + LB + X | Gamepad combo for the small rear-view camera (same as SmallCameraKey, follows SmallCameraKeyMode) on a gamepad: hold the first buttons and press the last one (game button names joined with '+', default LT + LB + X). None = no gamepad combo. Controller support has not been tested with a real controller. |
| FullScreenPad | LT + LB + B | Gamepad combo, hold it to see behind you on the whole screen (same as FullScreenKey) on a gamepad: hold the first buttons and press the last one (game button names joined with '+', default LT + LB + B). None = no gamepad combo. Controller support has not been tested with a real controller. |

**DebugLog**

| Setting | Default | What it does |
|---|---|---|
| Enable | false | Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off while playing normally. |

**General**

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Switches the whole mod on / off while playing. Off: no rear view is shown. |

**SmallCamera**

| Setting | Default | What it does |
|---|---|---|
| Height | 450 | Height of the small camera in screen pixels; the width follows at 16:9 (450 = 800x450) (360 to 540). |
| OffsetX | 0 | Moves the small camera sideways from its place under the minimap, screen pixels (negative = left, positive = right). It always stays on screen (-1500 to 1500). |
| OffsetY | 0 | Moves the small camera up or down from its place under the minimap, screen pixels (negative = up, positive = down). It always stays on screen (-1000 to 1000). |
| StatusEffects | Under | How the small camera treats the status-effect icons under the minimap. Under: it moves down below the icons that are showing. Behind: it stays in place and the icons are drawn over the camera picture. OnTop: it stays in place and covers the icons. |
