# Working on Bruhthrrr

## Building on Windows

Install Git, PowerShell 7, [just](https://github.com/casey/just), the .NET 10 SDK and the .NET 8 runtime. Run the IL2CPP game with MelonLoader once to generate its wrappers.

1. Keep a separate copy of the matching Mono build’s `Managed` folder and the adjacent `globalgamemanagers` file. Both game builds must be 0.4.9f5.
2. Copy [example.build.props](../example.build.props) to `local.build.props`. Set both loader roots to the game directory and `MonoAssembliesPath` to the separate `Managed` folder. Leave deployment off.
3. Run `just setup` to restore S1Interop 0.1.0 and prepare editor references. Open `Bruhthrrr.sln` with **DualRuntime / Any CPU**. Edit the shared C# source and run `just build`.

S1Interop [issue #5](https://github.com/ifBars/S1Interop/issues/5) can tie generated event repairs to one set of wrappers. The mod uses managed S1API lifecycle events, so the project excludes the unused repairs and keeps runtime validation. Revisit that exclusion before adding native event subscriptions or upgrading the compiler.

## What gets saved

The bikers’ own `Motorbike` is a prop. It has a seat and a scripted burnout, but lacks the controls that drive a player vehicle. [Motorcycle.cs](../Vehicles/Motorcycle.cs) copies the model from the registered `Motorbike_Chopper_V1` prefab onto an S1API clone of the Shitbox. The camp can be absent. The clone keeps four hidden wheels on a narrow track for suspension and stability.

Keep **`voidmoose_bruhthrrr_chopper`** stable. The game saves that code with the vehicle’s ID, position, rotation and paint. FishNet assigns prefab IDs in registration order, so every peer registers the same type at startup.

## Jeremy’s menu

[Sales.cs](../Sales.cs) adds one listing on the host after the prefab builds. IL2CPP can show the donor name even when the prefab reports Chopper. [Patches.cs](../Patches.cs) uses the vehicle code in `ModifyChoiceText` and `ModifyDialogueText` to fix the row and confirmation.

`CheckChoice` checks delivery space. `ChoiceCallback` rechecks the balance and space, spawns one owned bike, then charges the buyer. A client cannot confirm delivery before payment, so only the host gets the listing.

## While riding

`LandVehicle.Start` and `OnDestroy` add and remove each bike from [Riding.cs](../Vehicles/Riding.cs). The seated animation supplies the pose. [Handlebars.cs](../Vehicles/Handlebars.cs) uses the game’s Final IK solver on each arm after steering and lean. The grip coordinates are relative to V1’s steering pivot. Remeasure them if the model changes.

The biker’s burnout controller plays one 35-second recording, `BurnoutSFX`. It has no separate idle or driving loop. [MotorcycleAudio.cs](../Vehicles/MotorcycleAudio.cs) plays the opening on mount and on each throttle press. The same source fades before a restart. The car supplies the idle and moving engine sounds. Remote riders’ throttle is estimated from changes in speed.

## Packaging a release

Use `just bump patch alpha` to start a patch prerelease, `just bump alpha` to advance it or `just bump stable` to promote it. Add a dated `## [VERSION] - YYYY-MM-DD` entry to [CHANGELOG.md](../CHANGELOG.md) using the new version.

Run `just package`, then `just verify`. Include both DLLs and the two matching ZIPs in the release commit. `just ci` checks the packages without a game install.

With release approval, `just release` pushes the branch and annotated tag together. The [GitHub workflow](../.github/workflows/release.yml) checks the tag, changelog and both archives before publishing. Alpha and beta tags produce prereleases. If a push or upload fails, inspect the remote tag and any draft before retrying.
