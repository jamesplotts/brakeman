# Brakeman

A Railroader 0.6 mod that puts a brakeman on the radio while you switch.

When the engine you've selected is shoving (or pulling) toward a car, or toward the end of the track, a small radio panel counts down the car lengths the way a brakeman would:

> **10 cars... 5 cars... 3 cars... 2... one car... half a car... easy... easy... That'll do.**

- A **squelch** crackles with each new call.
- A **gauge** shows the car lengths left, turning amber and then red as you close in, with the exact distance and your speed.
- **SLOW DOWN** and a double beep if you're coming in too hot for the distance left.
- **That'll do** when the coupler makes, with the car you just coupled to.
- It also calls the **end of the track**, so you don't shove cars off the end of a spur.

It looks out of whichever end of the cut is leading, follows the switches as they're set, and ignores cars on other tracks. It only reads the game; it never touches your train.

## Install

1. In Railroader, turn on **Preferences > Features > Experimental > Allow Unsafe DLL Mods**, then restart the game.
2. Unzip into `Documents\Railroader\Mods\` (you should get `Mods\Brakeman\`).
3. On the main menu, open **Mods** and enable Brakeman.

## Settings

**Ctrl+Shift+B** turns the brakeman on and off. More settings are in `Brakeman.json` in the mod folder (written the first time the game runs):

| Setting | Default | |
|---|---|---|
| `Sound` | `true` | squelch and warning beeps |
| `Volume` | `0.35` | 0 to 1 |
| `CarLengthFeet` | `50` | how long a "car" is in the calls |
| `MaxCars` | `10` | start calling at this many car lengths |
| `Metric` | `false` | metres instead of feet |
| `ShowAtTop` | `true` | `false` puts the panel near the bottom of the screen |

## Building

Copy `Paths.user.example` to `Paths.user`, set `GameDir`, then `dotnet build Brakeman/Brakeman.csproj` (Debug deploys to `Documents/Railroader/ModDev/Brakeman`; `-c Release` makes `bin/Brakeman_<version>.zip`).

## License

MIT
