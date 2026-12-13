# Brakeman

**Download:** [railroadermods.com/mod/brakeman](https://railroadermods.com/mod/brakeman) (virus-scanned releases), or install and keep it updated with the [Switchyard mod manager](https://github.com/jamesplotts/switchyard).

A Railroader 0.6 mod that puts a brakeman on the radio while you switch.

When the engine you've selected is shoving (or pulling) toward a car, or toward the end of the track, the brakeman talks you in over the radio, counting down the car lengths:

> **"Ten cars... five cars to go... three cars... two... one car... half a car... easy, easy... That'll do, you got a joint."**

- It's all **voice**, with radio crackle and a squelch tail. There's nothing on screen. Most calls have a couple of wordings so it doesn't sound canned.
- **"Slow it down!"** if you're coming in too hot for the distance left.
- **"That'll do"** when the coupler makes.
- It calls the **end of the track** too ("That's the end of the track up ahead", then "Easy! End of track!"), so you don't shove cars off the end of a spur.
- Want to see the numbers as well? Turn on the **on-screen panel** in the settings: the call, a car-length gauge, the distance and your speed.

By default he only talks when a coupling is the point: when you're running the engine yourself, when the AI engineer is in yard mode, or when it's heading for a waypoint set to couple to a car. Road mode and ordinary waypoint moves stop short of other cars on their own, so he keeps quiet for those. You can change that in the settings.

It looks out of whichever end of the cut is leading, follows the switches as they're set, and ignores cars on other tracks. It only reads the game; it never touches your train.

## Install

1. In Railroader, turn on **Preferences > Features > Experimental > Allow Unsafe DLL Mods**, then restart the game.
2. Unzip into `Documents\Railroader\Mods\` (you should get `Mods\Brakeman\`).
3. On the main menu, open **Mods** and enable Brakeman.

## Settings

Open **Company > Settings** and pick **Brakeman** (under **Mods** in the list on the left). Everything saves as you change it:

![The Brakeman settings page in Company > Settings](docs/settings.png)

- **Brakeman on the radio** (also **Ctrl+Shift+B**), **Voice**, and a **Radio check** button to hear him.
- **Talk when…** separate switches for each way the engine can be driven:

  | | Default |
  |---|---|
  | You're driving | on |
  | AI engineer: yard mode | on |
  | AI engineer: coupling waypoint | on |
  | AI engineer: other waypoints | off |
  | AI engineer: road mode | off |

- **Car length** (what one "car" means in the count, 30–90 ft) and **Start calling at** (3–10 cars).
- **On-screen panel**: show it or not, at the top or bottom of the screen, in feet or metres.

His **volume** is with the game's own, under **Preferences > Sound > Brakeman** (100 is normal, like the others). It also follows the game's Main volume.

The same settings are in `Brakeman.json` in the mod folder if you'd rather edit the file.

## The voice

The lines in `Brakeman/Voice/` were made with the [Kokoro](https://github.com/thewh1teagle/kokoro-onnx) text-to-speech model (voice `am_michael`) and run through `sox` to sound like a handheld radio. `tools/voice/` has the script, the line list and the radio filter. To change a voice or a line, edit `lines.txt` and run `make.sh`. You can also drop your own 16-bit PCM WAVs into `Voice/`, named `<call>_<anything>.wav`.

## License

MIT

## Changelog

### 0.2.2

- The settings page now ends with a pointer to RailroaderMods.com for other mods.

### 0.2.1

- The Brakeman page in Company > Settings now sits alongside other mods' pages there (such as Cruisin'), whichever loads first.
