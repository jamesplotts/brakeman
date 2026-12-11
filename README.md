# Brakeman

A Railroader 0.6 mod that puts a brakeman on the radio while you switch.

When the engine you've selected is shoving (or pulling) toward a car, or toward the end of the track, the brakeman talks you in over the radio, counting down the car lengths:

> **"Ten cars... five cars to go... three cars... two... one car... half a car... easy, easy... That'll do, you got a joint."**

- It's all **voice**, with radio crackle and a squelch tail. There's nothing on screen. Most calls have a couple of wordings so it doesn't sound canned.
- **"Slow it down!"** if you're coming in too hot for the distance left.
- **"That'll do"** when the coupler makes.
- It calls the **end of the track** too ("That's the end of the track up ahead", then "Easy! End of track!"), so you don't shove cars off the end of a spur.
- Want to see the numbers as well? Set `ShowPanel` to `true` for the on-screen panel: the call, a car-length gauge, the distance and your speed.

He only talks when a coupling is the point: when you're running the engine yourself, when the AI engineer is in yard mode, or when it's heading for a waypoint set to couple to a car. Road mode and ordinary waypoint moves stop short of other cars on their own, so he keeps quiet for those.

It looks out of whichever end of the cut is leading, follows the switches as they're set, and ignores cars on other tracks. It only reads the game; it never touches your train.

## Install

1. In Railroader, turn on **Preferences > Features > Experimental > Allow Unsafe DLL Mods**, then restart the game.
2. Unzip into `Documents\Railroader\Mods\` (you should get `Mods\Brakeman\`).
3. On the main menu, open **Mods** and enable Brakeman.

## Settings

**Ctrl+Shift+B** turns the brakeman on and off. More settings are in `Brakeman.json` in the mod folder (written the first time the game runs):

| Setting | Default | |
|---|---|---|
| `Sound` | `true` | the brakeman's voice |
| `Volume` | `0.8` | 0 to 1 |
| `ShowPanel` | `false` | also show the on-screen panel |
| `CarLengthFeet` | `50` | how long a "car" is in the calls |
| `MaxCars` | `10` | start calling at this many car lengths |
| `Metric` | `false` | metres instead of feet (panel) |
| `ShowAtTop` | `true` | `false` puts the panel near the bottom of the screen |

## Building

Copy `Paths.user.example` to `Paths.user`, set `GameDir`, then `dotnet build Brakeman/Brakeman.csproj` (Debug deploys to `Documents/Railroader/ModDev/Brakeman`; `-c Release` makes `bin/Brakeman_<version>.zip`).

## The voice

The lines in `Brakeman/Voice/` were made with the [Kokoro](https://github.com/thewh1teagle/kokoro-onnx) text-to-speech model (voice `am_michael`) and run through `sox` to sound like a handheld radio. `tools/voice/` has the script, the line list and the radio filter. To change a voice or a line, edit `lines.txt` and run `make.sh`. You can also drop your own 16-bit PCM WAVs into `Voice/`, named `<call>_<anything>.wav`.

## License

MIT
