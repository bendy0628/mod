# MoreKnives — flourish prototype

**This is not merge material.** It is the pre-migration monolith with a reworked
Butterfly inspect on top, packaged so you can build it and watch it run. PR #1
carries the two pieces of it that survive review on their own; everything else
here is a prototype for a conversation.

It builds to `HowToFish.MoreKnives`, the same assembly name as
`ButterflyKnifeOnShop`, so it is a **drop-in replacement, not an addition** —
run one or the other, never both.

## Build and run

```bash
# from the repo root
dotnet build prototype/MoreKnivesFlourish/MoreKnivesFlourish.csproj -c Release \
  -p:GameRoot="D:\SteamLibrary\steamapps\common\How to Fish\How to Fish"
```

Then move your current `HowToFish.MoreKnives.dll` aside and drop the built one
into `BepInEx/plugins/`. It needs no `KnifeFramework` — this predates it.

Optional: launch with `-moreknives-gripcalibration` and press **F6** for the live
grip panel, **F11** to slow the inspect down to 0.15x, **F10** to A/B against the
vanilla clip.

## What to look at

Equip the Butterfly and press inspect.

1. **The mechanism is a linkage, not a hinge.** Blade and safe handle run one
   coordinate; the free handle sweeps twice the blade's angle because that is
   what the two-pin geometry does. Over the routine each of the three bodies
   travels 720° relative to the hand, and at any instant exactly one is
   stationary — the one being held.
2. **The hand changes handles**, twice, inside the seated closed poses. Nothing
   pops there because the anchor is referenced to that same pose, so the two
   grips are algebraically equal across the transfer windows.
3. **The knife stays in the hand.** The flourish turns about the pivot pin
   rather than about the Knife node's origin. The old track walked the pin up to
   6.14 units clear of the hand; wrist to index knuckle is 4.5, so the knife was
   leaving the fist by more than a hand's length. Pivot-locked it peaks at 0.67.
4. **It does not saw through the fingers.** The spin axis is 5° off the palm
   normal, so sliding the knife 2.8 along it moves the whole spin disc clear of
   the hand instead of dragging it through. Mean finger interpenetration over
   the flourish drops 0.39 → 0.10, and the knuckles stop being engulfed
   entirely (0.34 → 0.28, i.e. fingertips grazing rather than joints swallowed).
5. **Equipping it opens the knife.** 0.6 s, one flick, no throw — measured, a
   lift here makes things worse because the Idle finger pose is more closed than
   the Inspect one.

There is also a Karambit in here. **Yours supersedes it** — this one is
procedural geometry, yours has a properly licensed model. It is included only
because it exercises the mesh pipeline below; ignore the knife itself.

## How the numbers were arrived at

Nothing here was eyeballed. `MoreKnives.RigDump.txt` (F9) gives the r_IK chain's
local transforms; forward-kinematics them into Knife-bone space and you can
measure the fist's grip tunnel directly — fingertips to palm on X, index to
pinky on Y, fingertip arc to knuckles on Z. Every grip pose and clearance in
here was solved against that and against the real part geometry read back out of
the `.mkmesh`, then re-measured after the fact.

Two traps worth writing down, both of which produced confidently wrong numbers
before being caught:

- **Do not test against one box around the whole knife.** The air inside a
  curved blade's sweep is inside that box, and every finger reads as buried.
  Per-part boxes.
- **A ring's bounding box contains its hole**, so a finger correctly threaded
  through it reads as a collision. Exclude it.

## `blender/`

`mkbf.py` writes the MKBF v2 container; `karambit.py` builds the model and
exports it, and can render a preview so the shape can be iterated on visually:

```bash
blender --background --python blender/karambit.py -- \
  --preview out.png --export out.mkmesh --save out.blend
```

The exporter is a pass-through: the model is authored directly in the game's
model space (X across, Y long, Z thickness) and the winding convention was read
off the shipped `butterfly_v4.mkmesh` rather than guessed — `normal ==
cross(v1-v0, v2-v0)`, which is Blender's own, so neither coordinates nor winding
need converting.

## Known gaps

- Built on `src/KnifeVisualController.cs`, which `ButterflyKnifeOnShop.csproj`
  excludes from its build. Porting the flourish to the migrated layer is a
  design question, not a patch — the migrated provider drives the three pivots
  and leaves the arm to the native clip, whereas this replaces the clip.
- The grip calibration state is per-knife here. Upstream it is a single static
  set latched by the first knife to attach, which means a second knife is placed
  with the first one's GripPose. Worth fixing wherever that code ends up living.
