# SUBWAY - Last Signal

A first-person zombie wave shooter set in an abandoned subway station, **written by a local AI model** running on a local GPU. It was made as a test of what local AI can do today.

![Gameplay](docs/gameplay.gif)

**▶ [Watch the gameplay on YouTube](https://www.youtube.com/watch?v=J8gDBHnC_V8)**

> ⚠️ **Photosensitivity warning:** the game, the video and the GIF contain bright flashes and sudden full-screen blackouts.

## About the experiment

| | |
|---|---|
| **Model** | QWEN-3.8-flash-next, running locally on a GPU |
| **Purpose** | Testing the capabilities of local AI |
| **Engine** | Godot 4.7.2 (.NET), C# / .NET 8 |
| **Platform** | Windows x86_64 |

The code is published as the model left it, bugs included, so that it shows an honest result. This README, the GIF and the release packaging were prepared separately with Claude Code.

## What is in the game

- **Endless waves** of four enemy types: Shambler, Sprinter, Brute and Bile (a ranged spitter)
- **Seven weapons**, from a pistol and a pump shotgun to a light machine gun and an electric "Third Rail" gun
- **A shop between waves:** a handcar rolls in along the track and sells weapons, ammo and health
- **Generated in code:** the station, enemies, weapons, textures, music and most sound effects are built when the game runs. The zombie voices are recordings.
- **An autoplay bot** that can play the game by itself

## Download and play

1. Download the ZIP from the [latest release](../../releases/latest).
2. Extract the whole archive.
3. Run `SubWay-LastSignal.exe`.

The build is not signed, so Windows SmartScreen may show a warning. A GPU with Vulkan support is needed. There is no quit menu: **press Alt+F4 to exit**.

### Controls

| Key | Action |
|---|---|
| W A S D / arrows | Move |
| Mouse | Look |
| Left / right mouse button | Fire / aim |
| Shift, Ctrl, Space | Sprint, crouch, jump |
| R | Reload |
| 1-3, Q, mouse wheel | Switch weapon |
| F | Torch |
| E | Open the shop; press again to leave and start the next wave |
| 1-5 in the shop | Buy |

## Known issues

These were found when the finished game was tested and have been left in:

- Damage is applied twice (squared), so almost everything dies in one hit
- Automatic weapons fire a single shot per click when a person is playing
- Movement is slippery, because acceleration is scaled by frame time twice
- Headshots only register at very close range
- Brutes and spitters are swapped in the wave mix
- Spitters do not attack at close range
- The sixth shop item cannot be bought, and reopening the shop with Esc restocks it
- You can fall out of the map at the far end of a tunnel
- Being hit blacks out the whole screen, and muzzle flash can hide the target
- There is no main menu, pause or quit option

## Build from source

You need the [.NET version of Godot 4.7.2](https://godotengine.org/download) and the .NET 8 SDK or newer.

```
dotnet build SubWay.csproj
```

Then open the project in Godot and press F5. The `Windows` export preset is included.

Options go after `--`, for example to watch the bot play from wave 5:

```
godot --path . -- --autoplay --god --wave=5 --seed=4
```

## Credits and licence

- Zombie voices: according to the project source, recordings from [Mixkit](https://mixkit.co/), which stay under Mixkit's own licence
- Engine: [Godot Engine](https://godotengine.org/) (MIT)
- Project code: [MIT](LICENSE). The MIT licence does not cover the voice recordings in `assets/voice`.

---

## Česky

Střílečka z pohledu první osoby, ve které se v opuštěné stanici metra bráníš vlnám zombie. Hru vytvořil **lokální AI model QWEN-3.8-flash-next na GPU** jako test možností lokální AI. Kód je zveřejněný tak, jak ho model napsal, včetně známých chyb.

Stáhni si ZIP z [posledního vydání](../../releases/latest), celý ho rozbal a spusť `SubWay-LastSignal.exe`. Hra se ukončuje klávesami Alt+F4. Obsahuje silné záblesky.
