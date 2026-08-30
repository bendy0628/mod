# KarambitOnShop — Phase 3B Karambit grip and Inspect

Unpublished production build for `HowToFish.KnifeFramework` 0.1.0.

The pack registers `local.howtofish.karambit/karambit` with purchase proxy
`247`, skin `194`, gameplay item `63`, and the native server-authoritative price
of `$45`. The approved first-person GripPose is `(0.4500001, -1.70841372,
2.50262976)`, Euler `(65, 10, -160)`, scale `1.0`; canonical model scale is
unchanged at `0.48`.

## Grip and Inspect

- Idle still uses the approved Framework `GripPose`: position `(0.4500001,
  -1.70841372, 2.50262976)`, Euler `(65, 10, -160)`, scale `1.0`; the
  canonical model scale remains `0.48`. The Karambit controller applies one
  named, baseline-relative reverse-grip pose to the native `r_IK`, `Knife`,
  and right-finger bones.
- `KarambitInspectController` resolves the active Item's
  `Knife/KnifeAnimated/Hands/r_IK` hierarchy, captures runtime local
  position/rotation/scale, and owns those targets only during local
  first-person Inspect.
- Harmony lets the original `Tool.PlayInspectAnim(bool)` run for its server
  RPC and audio/event behavior, then stops only the local Karambit's native
  M9 `Animation` and starts the controller. A matching `PlayIdleAnim` postfix
  prevents native Idle from becoming a second local writer. Other weapons and
  remote observers keep their native path.
- The simple Inspect timeline is PresentStart (0.00–0.25 s), PresentBlade
  (0.25–0.70 s), Hold (0.70–1.05 s), and eased Return (1.05–1.45 s). It moves
  the wrist target with only a small authored Knife-local correction; there is
  no spin, release/regrab, procedural noise, custom AnimationClip, or
  viewmodel sway/bob write.
- The Framework-required `GripPose` and `InspectRoot` nodes are retained. The
  model-specific calibration is isolated in one `VisualOffset` transform under
  `KarambitVisualRoot`.
- The GLB importer constructs nodes in three passes: unparented node creation,
  declared parent-child edges, then only active-scene (or graph) roots beneath
  `VisualOffset`; leaf nodes are never promoted to scene roots.
- Lifecycle callbacks cancel Inspect and restore the captured baseline-relative
  Idle pose on attack, drop, identity change, disable, re-equip, or disposal.

Purchase, inventory, save/load, assets, materials, KnifeFramework, Butterfly,
and the existing selector UI are intentionally unchanged by this focused pass.

## Build

The project targets `netstandard2.1` and expects the game's BepInEx, Unity,
FishNet, and `Assembly-CSharp` assemblies at the `GameRoot` path in
`KarambitOnShop.csproj`. Build the release DLL with:

```powershell
dotnet build .\KarambitOnShop.csproj -c Release
```

The output is `bin\Release\netstandard2.1\HowToFish.Karambit.dll`.

## Model attribution

The bundled model is **“✦ KARAMBIT | RUBI ✦” by Diego Clemente** from
[Sketchfab](https://sketchfab.com/3d-models/karambit-rubi-6454fb033a6b486085fbd7496749be11),
licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
