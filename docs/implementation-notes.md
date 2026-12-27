# Working on Bruhthrrr

## Building on Windows

Install Git, PowerShell 7, [just](https://github.com/casey/just), the .NET 10 SDK and the .NET 8 runtime. Run the IL2CPP game with MelonLoader once to generate its wrappers.

1. Keep a separate copy of the matching Mono build’s `Managed` folder and the adjacent `globalgamemanagers` file. Both game builds must be 0.4.9f5.
2. Copy [example.build.props](../example.build.props) to `local.build.props`. Set both loader roots to the game directory and `MonoAssembliesPath` to the separate `Managed` folder. Leave deployment off.
3. Run `just setup` to restore S1Interop 0.1.0 and prepare editor references. Open `Bruhthrrr.sln` with **DualRuntime / Any CPU**. Edit the shared C# source and run `just build`.

S1Interop [issue #5](https://github.com/ifBars/S1Interop/issues/5) can tie generated event repairs to one set of wrappers. The mod uses managed S1API lifecycle events, so the project excludes the unused repairs and keeps runtime validation. Revisit that exclusion before adding native event subscriptions or upgrading the compiler.

## What gets saved

The bikers’ own `Motorbike` is a prop. It has a seat and a scripted burnout, but lacks the controls that drive a player vehicle. [Motorcycle.cs](../Vehicles/Motorcycle.cs) copies the model from the registered `Motorbike_Chopper_V1` prefab onto an S1API clone of the Shitbox. The camp can be absent. The clone keeps four hidden wheels on a narrow track for suspension and stability.

The Chopper uses the Cheetah’s dry and wet tire settings. Its own copy of the Cheetah torque curve falls to zero at 68 so reverse has a limit too. Gearing scales with mass and wheel radius. The paint shop aligns the rear of every vehicle to the same point, so [RepaintPreview.cs](../Vehicles/RepaintPreview.cs) aims the camera at the bike once the shop opens.

Keep **`voidmoose_bruhthrrr_chopper`** stable. The game saves that code with the vehicle’s ID, position, rotation and paint. FishNet assigns prefab IDs in registration order, so every peer registers the same type at startup.

## Jeremy’s menu

[Sales.cs](../Sales.cs) adds one listing on the host after the prefab builds. IL2CPP can show the donor name even when the prefab reports Chopper. [Patches.cs](../Patches.cs) uses the vehicle code in `ModifyChoiceText` and `ModifyDialogueText` to fix the row and confirmation.

`CheckChoice` checks delivery space. `ChoiceCallback` rechecks the balance and space, spawns one owned bike, then charges the buyer. A client cannot confirm delivery before payment, so only the host gets the listing.

## While riding

`LandVehicle.Start` and `OnDestroy` add and remove each bike from [Riding.cs](../Vehicles/Riding.cs). The seated animation supplies the pose. [Handlebars.cs](../Vehicles/Handlebars.cs) uses the game’s Final IK solver on each arm after steering and lean. The grip coordinates are relative to V1’s steering pivot. Remeasure them if the model changes.

The biker’s burnout controller plays one 35-second recording, `BurnoutSFX`. It has no separate idle or driving loop. [MotorcycleAudio.cs](../Vehicles/MotorcycleAudio.cs) plays the first 0.8 seconds on mount and on each throttle press, fading out before the tire squeal. The same source fades before a restart. The car supplies the idle and moving engine sounds. Remote riders’ throttle is estimated from changes in speed.

### Cornering and optional lighting

[Cornering.cs](../Vehicles/Cornering.cs) uses road speed, steering demand and observed yaw to bank the visual bike and its rider. Gearing scales the steering curve. It does not change the lean curve. Local input comes from the game while the driver has control. Other peers estimate the turn from replicated steering. The handlebar animation stays within the original grip range. At full input the lean target reaches up to 16° at 20 km/h, 28° at 40 km/h and 34° at 60 km/h.

On IL2CPP, [LightingMenu.cs](../Vehicles/LightingMenu.cs) filters Marco’s existing entries into a separate Chopper category. Each peer registers the same category. Marco handles purchases, and Chassis owns preview state, saving and synchronization. Keep both DLLs out of the build and packages.

[Xenon.cs](../Vehicles/Xenon.cs) guards the managed Chassis 1.16.0 xenon step only when the old game getter is missing. A working renderer runs normally. The fallback activates only on the matching missing-method exception for a Chopper. New Chassis versions skip the hook. [Headlamp.cs](../Vehicles/Headlamp.cs) follows the native headlight switch even when parked and without Chassis. The Headlight_Round slot on the cloned handlebars glows by default, so the off state zeros its emission with a property block. Switching on restores the previous block and applies any displayed xenon colour. The fallback also colours the beam and restores its original colour when the preview ends or the lights switch off. While xenon is active the lamp caps lens emission at 4 and overrides the cloned headlight’s volumetric effect. It restores the previous tracker settings with the lens. Spotlight intensity and camera bloom stay untouched.

## Packaging a release

Use `just bump patch alpha` to start a patch prerelease, `just bump alpha` to advance it or `just bump stable` to promote it. Add a dated `## [VERSION] - YYYY-MM-DD` entry to [CHANGELOG.md](../CHANGELOG.md) using the new version.

Run `just package`, then `just verify`. Include both DLLs and the two matching ZIPs in the release commit. `just ci` checks the packages without a game install.

With release approval, `just release` pushes the branch and annotated tag together. The [GitHub workflow](../.github/workflows/release.yml) checks the tag, changelog and both archives before publishing. Alpha and beta tags produce prereleases. If a push or upload fails, inspect the remote tag and any draft before retrying.
