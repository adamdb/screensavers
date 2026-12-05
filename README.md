# Toaster Flock, Aquarium, Freshwater Tank and Mowing Day

Four Windows 11 screen savers. Toaster Flock and Mowing Day are in the spirit of the
early-1990s classics. The two aquariums are realistic, real-time 3D. Everything is drawn
in code, with no image files. Each screen saver is a single file of 100 to 370 KB and
needs nothing Windows 11 does not already include. Each stays sharp at any resolution
and on every monitor, and keeps pace with the display's refresh rate.

**Toaster Flock**: chrome toasters on feathered wings, and the odd slice of toast, cross a
black screen from top right to bottom left.
- Three depth layers: distant toasters are smaller, dimmer and slower.
- Settings for flock size, speed and style. A style dresses toasters and toast alike:
  Light (chrome), Golden (brass), Dark (bronze), Burnt (scorched) or Assorted.
- "Retro pixels" style: chunky, hard-edged and dithered, with four wing positions.

**Aquarium**: an Indo-Pacific coral reef tank in 3D.

![Aquarium](docs/aquarium.jpg)

- Every fish comes from the same reef, and each species keeps to its own habits:
  - A pair of clownfish that never leave their magnificent sea anemone.
  - Blue and yellow tangs patrolling the open water.
  - Firefish hovering low by the rock.
  - A copperband butterflyfish picking over the rockwork.
  - A school of green chromis.
- Live rock crusted with coralline algae, Acropora, a brain coral, a red sea fan and the
  anemone, on rippled sand.
- Fish are modelled bodies that flex as they swim, with see-through fins and painted
  markings.
- Sunlight comes through the surface with moving caustics, soft shadows and light shafts.
  Water absorbs red first and fades distant things into blue.
- Settings for the number of fish and the speed.

**Freshwater Tank**: a Rio Negro blackwater tank in 3D, the Amazon tributary whose water
is stained the colour of tea by fallen leaves.

![Freshwater Tank](docs/freshwater.jpg)

- Every fish lives in that river:
  - Schools of cardinal and rummy-nose tetras.
  - Altum angelfish and Heckel discus holding station by the wood.
  - Corydoras rooting over the sand and darting up now and then for a gulp of air.
  - Marbled hatchetfish just under the surface.
- Waterlogged branches and roots, Amazon swords, a carpet of pygmy chain sword, leaf
  litter, and floating Salvinia that dapples the light.
- Settings for the number of fish and the speed. Most of the fish are tetras, which live
  in big schools.

Both aquariums need OpenGL 3.3, which any graphics driver from the last decade or so
provides. Without it they fall back to a simpler 2D tank, keeping sea fish and river fish
apart there too. If that happens, the reason is written to
`%TEMP%\Aquarium-opengl.txt` or `%TEMP%\FreshwaterTank-opengl.txt`. On a laptop with two
graphics chips, Windows may pick the slower one. To change that, open
**Settings > System > Display > Graphics**, add the `.scr` file and choose **High
performance**.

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

    ./build.sh              # all four
    ./build.sh Aquarium     # or just some: Toasters, Aquarium, Freshwater, Mower

The results are in `dist/`.

## Install

    powershell.exe -ExecutionPolicy Bypass -File "$(wslpath -w install.ps1)" -Select Aquarium

This copies all four to `%LOCALAPPDATA%\ToasterFlock`, selects the one you name and opens
Screen Saver Settings. Options:

| Option | Effect |
| --- | --- |
| `-Select <name>` | `Toasters`, `Aquarium`, `Freshwater` or `Mower`. Without it, the current choice is kept if it is one of these, otherwise Toaster Flock is selected. |
| `-NoDialog` | Don't open Screen Saver Settings afterwards. |
| `-System` | Also copy them into System32 so all four appear in the Screen Saver Settings list. This asks for administrator rights. |

Without `-System`, the Screen Saver Settings list shows only the one that is selected. To
switch, run the script again with another `-Select`, or right-click a `.scr` file and
choose **Install**.

To remove them, pick another screen saver and delete `%LOCALAPPDATA%\ToasterFlock`. If
you used `-System`, also delete the four `.scr` files from `C:\Windows\System32`.

## Layout

Each screen saver is the shared engine in `src/Core` plus one product folder. The two
aquariums also share `src/Tank`.

| File | Purpose |
| --- | --- |
| `src/Core/Program.cs` | Entry point: `/s` run, `/p <hwnd>` preview, `/c` settings, developer switches |
| `src/Core/SaverWindow.cs` | The window, the frame loop, and what ends the screen saver |
| `src/Core/Scene.cs` | Scene base class (back buffer, dirty rectangles), sprite sheets, drawing helpers |
| `src/Core/Settings.cs`, `ConfigForm.cs` | Options declared by each product; the settings dialog; `HKCU\Software\ToasterFlock` |
| `src/Core/Native.cs` | Win32 declarations and the `Surface` pixel buffer |
| `src/Core/DevArt.cs` | A made-up desktop for testing, so tests never capture the real one |
| `src/Core/Gl.cs`, `GlScene.cs`, `Math3D.cs` | OpenGL 3.3 without libraries; a scene drawn by the graphics card, with a 2D fallback; vectors and matrices |
| `src/<Product>/Product.cs` | Name, options, icon and how to make its scene |
| `src/Toasters/` | `Art.cs` toasters, wings and toast; `Flock.cs` movement; `ToasterScene.cs` |
| `src/Tank/` | `TankScene.cs` fish behaviour, camera and the render passes; `TankShaders.cs` water, light, fish and post-processing; `FishModel.cs` fish bodies and fins built from profiles; `Scenery.cs` geometry helpers; `AquaArt.cs`, `AquaScene.cs` the 2D fallback |
| `src/Aquarium/` | `ReefSpecies.cs` the reef fish; `ReefModels.cs` rock, corals and anemone; `ReefShaders.cs` their surfaces; `ReefScene.cs` where each species goes |
| `src/Freshwater/` | `RiverSpecies.cs` the river fish; `RiverModels.cs` wood, plants and leaves; `RiverShaders.cs` their surfaces; `RiverScene.cs` where each species goes |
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
- Aquarium and Freshwater Tank: `Fish`, `Speed`. There are also test-only keys:
  - `Showcase=1` lines up one of each species for a close look; `Angle` turns them.
  - `Start` sets the clock, in seconds, which moves the camera.
  - `NoGl=1` forces the 2D fallback.
  - `Skip` turns render passes off for timing: 1 shafts, 2 bloom, 4 shadows,
    8 multisampling, 16 scenery, 32 fish, 64 final composite. Add them together.
- Mowing Day: `Speed`, `Start`.

## License

MIT. See [LICENSE](LICENSE).
