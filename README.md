# Hollow Planet Rescue

A 3D cockpit shooter for Meta Quest 3 and PC, made with Unity. It takes the arcade idea of defending people from abduction and wraps it around a small, cratered moon you can fly all the way around.

![Preview of the cockpit](Docs/preview-battle.png)

*The previews were drawn outside Unity from the game's own models, so the game itself may look slightly different.*

## Opening it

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
- Your ship holds six people. Fly low and slow to set them down. If the ship is destroyed, everyone aboard is lost.
- Two deep craters hold a **base** with a lit landing pad. Landers never take people from a base, so it is the best place to drop them off.
- A smart bomb destroys every enemy nearby and never hurts people. You earn another every 10,000 points, and a new ship every 20,000.
- If everybody is lost, every lander turns into a mutant until people return a few waves later.

## Reading the cockpit

The instruments use symbols and numbers instead of words. Everywhere you look, a triangle is a lander, a star is a mutant, and a small figure is a person.

**Ahead of you**

- The **crosshair** shows where your guns point. It closes up when a shot would hit.
- Yellow **corner brackets** mark the enemy you are locked on to, with its distance.
- The **small circle with a dot** shows where that enemy will be when your shot arrives. Put the crosshair on it and fire.

**On the dashboard**

- The **radar** is in the middle. You are at the centre, ahead is up, and the edge is the far side of the moon. A stem shows how far something is above or below you.
- **Arrows beside the radar** point the way to steer for threats you cannot see, with their distance. Threats to your left are on the left, threats to your right on the right. Bigger means closer. A figure next to the triangle means someone is being taken.
- An enemy you can see through the canopy has no arrow and no symbol on the radar. Both come back when it leaves your view.
- Further left are your speed, shield and ships. Further right are smart bombs, the six seats, and an arrow with the distance to the nearest base.

![A base at the bottom of a crater](Docs/preview-base.png)

## Made for colour-blind players

Colour is never the only clue. Every object has its own shape, movement and sound, and a bright outline. There are three palettes, including one with no colour at all. The tests check contrast under simulated protanopia, deuteranopia and tritanopia. The pause menu has the palettes, outline thickness and radar icon size.

## Comfort

The ship never rolls, the cockpit frame stays still in your view, and the edges of the view darken as you turn. You can change that shading in the pause menu.

## How the code is organised

- `Assets/Scripts/Core`: the rules, models, instruments, sounds and palettes. **`Tuning.cs` holds every number that affects how the game feels.**
- `Assets/Scripts/Game`: drawing, sound playback, controls, cockpit and menu.
- `Assets/Resources/Shaders`: the moon, the ships and people, and the lights.
- `Assets/Editor`: automatic project setup.
- `Tools/SimTests`: tests that run without Unity. With the .NET 8 SDK: `dotnet run --project Tools/SimTests`

There are no art or audio files: shapes and sounds are all generated by code.

## Next

- Open the gates under the two bases, and build caves with bases inside
- More enemies and stargates
