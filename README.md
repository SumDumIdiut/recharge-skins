# recharge-skins (Skinmod)

Custom player skins for IGTAP, as a [Recharge](https://github.com/SumDumIdiut/recharge) mod (id `recharge.customskins`).

- Player sprites (sprite sheets, grid sheets, `.kra` / `.ora` layered files), with per-skin sound effects.
- Dash and double-jump indicators.
- Ghosts and clones (replays, multiplayer players) are reskinned too, without touching save data.
- Pick a skin in the Recharge app or from the pause menu (**Mods → Skinmod**); it applies live.

Skinmod ships with Recharge: the app installs it with its loader. It was built into Recharge's loader until loader 1.1.0
and is its own mod again since then. Skins and the chosen skin stay where they always were:
`Recharge/Mods/recharge.customskins/data/`.

## Building

The project references the game's own Unity DLLs and Recharge's DLLs in place; nothing is copied into the build.

```
dotnet build -c Release
```

By default both come from the game's `IGTAPfullGame_Data/Managed` folder (Recharge's loader installs its DLLs there).
Override with `-p:GameManagedDir=<Managed folder>` and `-p:RechargeDir=<folder with Recharge.*.dll>`.
It needs loader 1.1.0 or newer. A release is `RechargeSkinmod.dll` + `mod.json`, zipped together.

## Indicator art

A skin folder can also hold optional art for the dash and double-jump indicators floating by the player. The game's own indicator code keeps running (position, bobbing, animation); the skin is just drawn over it.

- `dash.png` - each dash indicator is a dot orbiting the player's head, drawn as 12 sprite frames: the dot passing in front (frames 1-7, arcing left to right) then behind (frames 8-12, right to left). The sheet is a grid of **12 columns x 1 row** on the same magenta guide grid as the player sheet, frames in that order. Start from [`templates/skin-template/dash.png`](templates/skin-template/dash.png), which holds the vanilla frames at their true positions (a 64px game frame at 128px per cell; any cell size works). A plain image that isn't on the grid is drawn as a static dot, and the behind-the-head dot is hidden.
- `doublejump.png` (or `jump.png`) - a single image, drawn over the double-jump indicator. Start from [`templates/skin-template/doublejump.png`](templates/skin-template/doublejump.png).

Both are scaled to cover the same area as the vanilla sprite, and are never taken as the skin's own player image (which is the first other image in the folder).

`templates/skin-template/` is a complete, ready-made skin folder holding everything vanilla: `skin-template.png` (the player sheet, all 6 animation rows), `dash.png`, `doublejump.png`, and `sounds/` with the default `BigJump`, `Dash`, `AirJump`, `Death`, `MetalSlide`, `GrassSlide`, `MetalFootstep`, `GrassFootstep`, `MetalLand` and `Tired` sounds. Copy the folder into your skins folder, rename it, and edit whatever you like - anything you leave alone stays vanilla. Sounds with several vanilla variants (jump, footsteps) hold the first variant, and there's no `SmallJump.wav` because the game has no small-jump sound to export.

## License

MIT, see [LICENSE](LICENSE).
