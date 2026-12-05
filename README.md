# Toaster Flock, Aquarium and Mowing Day

Three Windows 11 screen savers in the spirit of the early-1990s classics. Each has its own
artwork, drawn in code. Each is a single file of about 80 KB, needs nothing Windows 11
does not already include, stays sharp at any resolution and on every monitor, and keeps
pace with the display's refresh rate.

**Toaster Flock**: chrome toasters on feathered wings, and the odd slice of toast, cross a
black screen from top right to bottom left.
- Three depth layers: distant toasters are smaller, dimmer and slower.
- Settings for flock size, speed and style. A style dresses toasters and toast alike:
  Light (chrome), Golden (brass), Dark (bronze), Burnt (scorched) or Assorted.
- "Retro pixels" style: chunky, hard-edged and dithered, with four wing positions.

**Aquarium**: a tropical tank seen through the glass.
- Fish: clownfish, yellow tangs, angelfish, goldfish, puffers and a school of tetras.
- The fish swim at three depths, turn around and wander off and back. The tank also has
  swaying kelp and grass, a jellyfish, and a stream of bubbles from an air stone.
- Settings for the number of fish and the speed.

**Mowing Day**: a ride-on mower works across the screen in stripes. It turns your desktop
into a striped lawn of light and dark bands. Once it is done, the lawn grows back,
patchy and shaggy with clover and dandelions, and the mower comes round again in the
other direction.
- Clippings fly from the side chute, coloured like whatever is being cut.
- Settings for speed and whether to start from your desktop or from an overgrown lawn.
- Starting from your desktop puts a picture of it on screen while it is being mowed. That
  takes about two minutes at the default speed. If you lock your PC with the
  screen saver, choose "Overgrown lawn" so nothing on your screen stays visible.

## Build

From WSL, using the C# compiler that ships with Windows:

    ./build.sh              # all three
    ./build.sh Aquarium     # or just some: Toasters, Aquarium, Mower

The results are in `dist/`.

## Install

    powershell.exe -ExecutionPolicy Bypass -File "$(wslpath -w install.ps1)" -Select Aquarium

This copies all three to `%LOCALAPPDATA%\ToasterFlock`, selects the one you name and opens
Screen Saver Settings. Options:

| Option | Effect |
| --- | --- |
| `-Select <name>` | `Toasters`, `Aquarium` or `Mower`. Without it, the current choice is kept if it is one of these, otherwise Toaster Flock is selected. |
| `-NoDialog` | Don't open Screen Saver Settings afterwards. |
| `-System` | Also copy them into System32 so all three appear in the Screen Saver Settings list. This asks for administrator rights. |

Without `-System`, the Screen Saver Settings list shows only the one that is selected. To
switch, run the script again with another `-Select`, or right-click a `.scr` file and
choose **Install**.

To remove them, pick another screen saver and delete `%LOCALAPPDATA%\ToasterFlock`. If
you used `-System`, also delete the three `.scr` files from `C:\Windows\System32`.

## Layout

Each screen saver is the shared engine in `src/Core` plus one product folder.

| File | Purpose |
| --- | --- |
| `src/Core/Program.cs` | Entry point: `/s` run, `/p <hwnd>` preview, `/c` settings, developer switches |
| `src/Core/SaverWindow.cs` | The window, the frame loop, and what ends the screen saver |
| `src/Core/Scene.cs` | Scene base class (back buffer, dirty rectangles), sprite sheets, drawing helpers |
| `src/Core/Settings.cs`, `ConfigForm.cs` | Options declared by each product; the settings dialog; `HKCU\Software\ToasterFlock` |
| `src/Core/Native.cs` | Win32 declarations and the `Surface` pixel buffer |
| `src/Core/DevArt.cs` | A made-up desktop for testing, so tests never capture the real one |
| `src/<Product>/Product.cs` | Name, options, icon and how to make its scene |
| `src/Toasters/` | `Art.cs` toasters, wings and toast; `Flock.cs` movement; `ToasterScene.cs` |
| `src/Aquarium/` | `AquaArt.cs` fish, jellyfish, weed and tank; `AquaScene.cs` swimming and schools |
| `src/Mower/` | `MowerArt.cs` mower and lawn tiles; `MowerScene.cs` mowing, clippings and regrowth |

Developer switches. None of them shows a window on screen:

| Switch | Output |
| --- | --- |
| `/sheet out.png [unit]` | Every sprite frame |
| `/frame out.png <w> <h> [s1,s2,...] [Key=value ...]` | The screen after that many seconds, using a made-up desktop |
| `/bench log.txt [seconds] [w h] [Key=value ...]` | Frame timings from a window parked off-screen |
| `/icon out.ico` | The program icon |
| `/capturetest log.txt` | Whether screen capture works: statistics only, never an image |

`Key=value` overrides a setting for that run. The keys are:
- Toaster Flock: `Count`, `Speed`, `Toast`.
- Aquarium: `Fish`, `Speed`.
- Mowing Day: `Speed`, `Start`.

## License

MIT. See [LICENSE](LICENSE).
