# KnifeFramework

KnifeFramework is a BepInEx dependency/library for custom knife content mods for *How to Fish*. Installing KnifeFramework alone adds no custom knife content: the selector contains only Original M9 until an installed content pack registers a provider.

## Content-pack contract

Content packs compile-reference `HowToFish.KnifeFramework.dll`, declare a hard BepInEx/Thunderstore dependency, and register a `KnifeRegistration` in startup. `KnifeContentId` (`ownerGuid/contentKey`) is the authoritative logical identity. Purchase proxy IDs and skin codes are distinct temporary/network-save transport values; native gameplay remains item ID 63.

The framework creates `KnifeFrameworkAttachmentRoot -> GripPose -> InspectRoot` for the currently implemented `FirstPersonHeld` presentation kind. A provider creates and disposes only its own visual beneath the supplied `PresentationRoot`. Its `IKnifeVisualInstance.Root` must be one stable GameObject for the instance lifetime and must already be a direct child of that root; malformed providers fall back to native M9 geometry. `WorldDropped`, `RemoteHeld`, and `Inventory` are present in the public presentation-kind API for forward compatibility but use native fallback in 0.1.0.

## Versioning and limitation

For 0.x, documented minor releases may break the public API; patch releases do not intentionally do so. Version 0.1.0 accepts only the native server-authoritative knife price of **$45**. It does not add a network handshake, custom prefab, custom Inspect system, or save format.

## Development tests

Run `dotnet run --project tests/KnifeFramework.Tests.csproj` from this project. Tests use simulated registrations and placeholder providers only; no test knife is compiled into the release DLL. Live game testing is still required for the Harmony purchase path and Unity renderer lifecycle.
