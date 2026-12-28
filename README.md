# Hollow Planet Rescue

A 3D cockpit shooter for Meta Quest 3 and PC, made with Unity. It takes the arcade idea of defending people from abduction and wraps it around a small, cratered moon you can fly all the way around, and through.

![Preview of the cockpit](Docs/preview-battle.png)

*The previews were drawn outside Unity from the game's own models, so the game itself may look slightly different.*

## Playing in a browser

**https://eddiegent.github.io/hollow-planet-rescue/**

Nothing to install. The page is about 29 MB, so give it a moment the first time.

- **Meta Quest**: open the address in the headset's own browser and press **Play in the headset**. The controls are the Quest ones below.
- **Computer**: keyboard and mouse, or a gamepad.
- **Phone or tablet**: tilt to steer, or use your thumb.

The installed Unity version should run more smoothly on a headset, because a browser adds work of its own. If the picture is not smooth, the browser version turns off shadows and then reflections by itself.

## Opening it in Unity

1. Install **Unity 6.3** (any 6000.3 version) from Unity Hub, with **Android Build Support** if you want to play on a Quest.
2. In Unity Hub choose **Add project from disk** and pick this folder. If Hub offers to switch to your 6000.3 version, accept.
3. If Unity asks to enable the new input system, choose **Yes**. The editor restarts.
4. The project sets itself up the first time it opens. If anything looks off, choose **Hollow Planet > Set up project**.
5. Press **Play**.

### Playing on a Quest 3

1. Turn on developer mode for the headset in the Meta Horizon phone app, then connect it by USB.
2. Choose **Hollow Planet > Switch to Meta Quest build**.
3. Choose **File > Build And Run**.

With Quest Link on Windows you can also just press Play with the headset connected.

## Controls

| | Quest | Gamepad | Keyboard and mouse |
|---|---|---|---|
| Fly forward, back, sideways | Left stick | Left stick | W A S D |
| Steer | Right stick | Right stick | Mouse or arrow keys |
| Shoot | Right trigger, aim by pointing | Right trigger | Left click or Ctrl |
| Launch the hand | Left trigger, aim by pointing | Left trigger | Right click or E |
| Smart bomb | X, or slap the big yellow button | Y | B or middle click |
| Turn around instantly | A | A | Space |
| Pause and options | Y or menu | Start | Esc |
| Recentre the view | Click right stick | | R |

## How to play

- **Landers** are saucers with three folding arms. They come down, grab a person and climb. If they get high enough the person is lost and the lander becomes a **mutant**, a four-winged attack ship that hunts you.
- Shoot a lander that is carrying someone, then launch the hand to catch them as they fall. A short fall is safe, a long one is not.
- You can snatch a person straight from a lander for more points, but the lander survives and comes after you.
- The hand only grabs people who are falling or being carried. A square appears around anyone it can reach.
- Your ship holds six people. Fly low and slow to set them down. If the ship is destroyed, everyone aboard is lost, and the next ship starts outside.
- Two deep craters lead down into the **caves**. Lamps mark the holes. Fly in between the two tall lamps, where the ramp starts. The arrow on the dashboard leads you there.
- Each ramp ends in a hall with a **base**. Hover slowly over the landing pad and your passengers get out, for twice the points of a drop on the surface. Landers never go into the caves, so people there are safe.
- Two tunnels join the bases, a short one and a long one through a cavern with rock pillars. You can go in through one crater and come out of the other. Bands of yellow light mark the way through the tunnels.
- Your ship slows down in the caves, and scraping a wall does no harm. Hitting one hard does. Mutants will follow you in.
- People who land in one of these craters run down to the base by themselves.
- A smart bomb destroys every enemy nearby and never hurts people. You earn another every 10,000 points, and a new ship every 20,000.
- If everybody is lost, every lander turns into a mutant until people return a few waves later.

## Reading the cockpit

The instruments use symbols and numbers instead of words. Everywhere you look, a triangle is a lander, a star is a mutant, and a small figure is a person.

**Ahead of you**

- The **crosshair** shows where your guns point. It closes up when a shot would hit.
- Yellow **corner brackets** mark the enemy you are locked on to, with its distance.
- The **small circle with a dot** shows where that enemy will be when your shot arrives. Put the crosshair on it and fire.

**On the dashboard**

- The **radar** is in the middle. You are at the centre, ahead is up, and the edge is the far side of the moon. In the caves it becomes a map of the tunnels and bases.
- To the left are your speed, shield and ships. To the right are smart bombs, the six seats, and an arrow with the distance to the nearest base. Underground the arrow follows the tunnels.

**On the side windows**

- **Arrows** point the way to steer for threats you cannot see, with their distance. Threats to your left are on the left window, threats to your right on the right. Bigger means closer. A figure under the triangle means someone is being taken.
- An enemy you can see through the canopy has no arrow and no symbol on the radar. Both come back when it leaves your view.

![The way down into the caves](Docs/preview-crater.png)

![A base in the caves](Docs/preview-base.png)

## Made for colour-blind players

Colour is never the only clue. Every object has its own shape, movement and sound, and a bright outline that fades away when you are close enough not to need it. Outline 4 or 5 keeps it on at every distance. There are three palettes, including one with no colour at all. The tests check contrast under simulated protanopia, deuteranopia and tritanopia. The pause menu has the palettes, outline thickness and radar icon size.

## Comfort

The ship never rolls, the cockpit frame stays still in your view, and the edges of the view darken as you turn. You can change that shading in the pause menu.

## Looks and speed

The ships, the bases and the cockpit reflect the moon around them and cast shadows on themselves. The pause menu can turn reflections and shadows off, one at a time, if the picture is not smooth.

**Headset view** in the same menu draws for both eyes, the left eye only or the right eye only. With one eye, that eye is put in the middle of the cockpit and the other display stays black. The headset then has close to half as many dots to work out.

## How the code is organised

- `Assets/Scripts/Core`: the rules, models, instruments, sounds and palettes. **`Tuning.cs` holds every number that affects how the game feels.**
- `Assets/Scripts/Game`: drawing, sound playback, controls, cockpit and menu.
- `Assets/Scripts/Core/Cave.cs`: the shape of the caves. The walls you see and the walls you hit come from the same formula.
- `Assets/Scripts/Game/Lighting.cs`: the pictures used for reflections and shadows.
- `Assets/Resources/Shaders`: the moon, the ships and people, and the lights.
- `Assets/Editor`: automatic project setup.
- `Web`: the browser version. It runs the same rules from `Core`, compiled for the browser, and draws them with Three.js. `Web/build.sh` builds it into `Web/out`, and the `gh-pages` branch holds the result. `Web/Engine/Entities.cs` replaces the file of the same name in `Core`: in level flight it dips the nose so the horizon stays in view, which **Follow curve** turns off.
- `Tools/SimTests`: tests that run without Unity. With the .NET 8 SDK: `dotnet run --project Tools/SimTests`. Add part names to run only some, for example `-- caves bases`.

There are no art or audio files: shapes and sounds are all generated by code. `Web/Site/three.min.js` is [Three.js](https://threejs.org), under the MIT licence.

## Next

- More enemies and stargates
