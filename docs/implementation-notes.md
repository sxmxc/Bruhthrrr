# Working on Bruhthrrr

## Building on Windows

Install Git, PowerShell 7, [just](https://github.com/casey/just), the .NET 10 SDK and the .NET 8 runtime. Use Schedule I **0.4.9f5** for both runtimes.

1. Launch the IL2CPP game once with MelonLoader to generate the wrappers. Keep a separate copy of the matching Mono build’s `Managed` folder and the adjacent `globalgamemanagers` file.
2. For a new checkout, copy [example.build.props](../example.build.props) to `local.build.props`. Point both loader roots at the game directory and `MonoAssembliesPath` at the separate `Managed` folder. Leave deployment disabled. Keep this file and all game references local.
3. Run `just setup` to restore S1Interop 0.1.0 and prepare editor references. Open `Bruhthrrr.sln` with **DualRuntime / Any CPU**. Edit the shared C# source and run `just build`. The project uses S1API.Forked 3.3.0.

S1Interop [issue #5](https://github.com/ifBars/S1Interop/issues/5) can tie generated event repairs to one set of wrappers. The mod subscribes to managed S1API lifecycle events. The finish panel passes managed actions to S1API’s `EventHelper` for both button registration and removal. The mod calls no native event accessors, so the project excludes the unused repairs and keeps runtime validation. Review that exclusion before adding native event subscriptions or upgrading the compiler.

## The Chopper prefab

The bikers’ `Motorbike` has a seat and a scripted burnout but lacks player driving controls. [Motorcycle.cs](../Vehicles/Motorcycle.cs) copies the model from the registered `Motorbike_Chopper_V1` prefab onto an independent S1API clone of the Shitbox. This works before the bikers arrive in town. Their bikes, dialogue and schedules stay intact.

The clone keeps four hidden wheels on a narrow track. It uses the Cheetah’s dry and wet tyre settings and a copy of its torque curve. The curve drops to zero at 68 to limit reverse speed. Gearing scales with mass and wheel radius.

The paint shop lines up the rear of every vehicle at the same point. [RepaintPreview.cs](../Vehicles/RepaintPreview.cs) centres the camera on the shorter bike once the shop opens.

Keep the native storage reference on the clone with zero slots and disabled trunk interactions. A loading dock registers a stopped bike as occupying the bay and reads its empty item list. Setting storage to null breaks that check.

### Biker finishes

Schedule I 0.4.9f5 has three textured Chopper finishes. V2 uses `Chopper_Paint02` with `paint02`, V4 uses `Chopper_Paint04` with `paint04` and V5 uses `Chopper_Paint05` with `paint01`. V1 and V3 are solid colours. The same material slots cover the tank, mudguard and front shocks across the variants.

[BikerFinish.cs](../Vehicles/BikerFinish.cs) reads the native URP texture, metallic and smoothness values into property blocks on the clone’s paint slots. Standard paint restores the original blocks. [FinishPanel.cs](../Vehicles/FinishPanel.cs) keeps the free selector separate from the regular shop’s paid `EVehicleColor` swatches. [FinishMenu.cs](../Vehicles/FinishMenu.cs) registers the same options through [Marco’s public category API](https://github.com/DooDesch-Mods/ScheduleOne-MarcosBodyshop#for-mod-authors).

Previews stay local. The host stores the installed variant by vehicle GUID in an S1API saveable. In a Steam lobby the host publishes the variant against each spawned bike’s FishNet object ID. Peers read the lobby value every half second, including after a late join. The base game keeps ownership of paint colours and vehicle saves. The finishes require no packaged textures or extra network prefabs.

## Saves and ownership

Keep **`voidmoose_bruhthrrr_chopper`** stable. Schedule I saves this code with the vehicle’s ID, position, rotation and paint. FishNet assigns prefab IDs in registration order, so [Core.cs](../Core.cs) registers the same type on every peer at startup, before looking for optional mods.

Chassis stores upgrades separately. With Chassis absent, the game can still load an owned Chopper and [Tuning.cs](../Vehicles/Tuning.cs) leaves the steering and gearing multipliers at 1. The startup log reports the prefab’s base gearing and top speed. Those numbers alone cannot tell you which upgrades a particular bike has.

## Jeremy’s menu

[Sales.cs](../Sales.cs) adds one listing on the host once the save loads and the prefab passes its checks. IL2CPP can show the donor name even when the prefab reports Chopper. [Patches.cs](../Patches.cs) uses the vehicle code in `ModifyChoiceText` and `ModifyDialogueText` to fix the row and confirmation.

`CheckChoice` checks delivery space. `ChoiceCallback` consumes the selection once, rechecks funds and space, then spawns the bike. The host verifies ownership before charging the buyer. A client cannot confirm delivery before payment, so only the host gets the listing.

## Riding

`LandVehicle.Start` and `OnDestroy` add and remove bikes from [Riding.cs](../Vehicles/Riding.cs). The seated animation supplies the pose. [Handlebars.cs](../Vehicles/Handlebars.cs) uses the game’s Final IK solver on each arm after steering and lean. The grips are relative to V1’s steering pivot. Remeasure them if the model changes.

The bikers’ `BurnoutSFX` is one streamed recording. [MotorcycleAudio.cs](../Vehicles/MotorcycleAudio.cs) plays the first 0.8 seconds on mount and each throttle press. [EngineLoop.cs](../Vehicles/EngineLoop.cs) alternates two sources on the clone. They crossfade between idle (33.66–34.71 s), acceleration (6.16–8.32 s) and cruising (21.85–23.28 s). The game supplies the clip and mixer. A failed seek restores the donor engine.

[EngineEnvelope.cs](../Vehicles/EngineEnvelope.cs) estimates remote demand from speed changes. A sustained speed plateau settles into cruise even with the gas held. Releasing the gas or braking reduces pitch and volume. The loop reads the native pitch multiplier so Chassis tuning can change it.

### Steering and lean

[Cornering.cs](../Vehicles/Cornering.cs) limits steering to 36° at low speed. Extra lock from Chassis gearing and steering fades between 20 and 60 km/h. At 60 km/h and above the limit is 16° or less.

The visible bike and rider bank together while the four wheel contacts stay upright. Local steering input holds the lean as the front wheels self-centre. Other players see lean estimated from replicated steering. Road speed, input and yaw determine the target. At full input the maximum is 16° at 20 km/h, 28° at 40 km/h and 34° at 60 km/h. Reverse lean is capped at 3°.

On reversal the model starts to straighten while the wheels return to centre. Bounding the spring velocity prevents overshoot when the target changes. Remote lean ignores the last 3° of steering that the native replication threshold can leave behind.

The game positions the four hidden wheel models during physics updates. The difference in average left and right hub heights in chassis space gives an estimate of body roll. Compensation is capped at 12° and fades to zero if either side lacks a pair of valid hubs. The IL2CPP package check rejects direct calls to `WheelCollider.GetGroundHit`. Passing `WheelHit` through that wrapper caused a native crash during the first lean in alpha.2.

## Optional tuning on IL2CPP

`OnLateInitializeMelon` looks for DooDesch’s registered mods. Keep both DLLs out of the build and packages. With Chassis present, the bike reads steering and gearing on mount and every half second while riding.

[LightingMenu.cs](../Vehicles/LightingMenu.cs) builds the Chopper’s **Lighting** menu from Marco’s existing xenon and underglow entries. Each peer registers the category. Reusing the entries preserves Marco’s prices, camera and purchase callbacks. Chassis handles previews, saving and synchronisation. The category filters apply only to the Chopper.

### Headlamp

[Headlamp.cs](../Vehicles/Headlamp.cs) checks the replicated headlight switch every frame, even while parked. The `Headlight_Round` material on the handlebars glows by default. A property block on that slot zeros emission when the switch is off. Turning it on restores the previous block and any selected xenon colour. This works without Chassis.

For xenon, the lens emission is capped at 4 and the lamp’s volumetric cone is disabled to reduce glare. The road light keeps its intensity. Leaving xenon restores the previous settings. Camera bloom and shared materials stay untouched.

[Xenon.cs](../Vehicles/Xenon.cs) hooks the Chassis xenon step only on 1.16.0 when the game lacks `OptimizedLight._Light`. It tries the original step first so a backported fix can run. Only a matching missing-getter exception on a Chopper activates the beam colour fallback. Other versions bypass the hook.

## Packaging a release

1. Start a feature release with `just bump minor alpha` or a fix with `just bump patch alpha`. Use `just bump alpha` or `just bump beta` to advance a prerelease and `just bump stable` to promote it.
2. Add one dated `## [VERSION] - YYYY-MM-DD` section to [CHANGELOG.md](../CHANGELOG.md). Its body becomes the GitHub release notes. For stable releases, cover changes since the last stable version. Update the [README download links](../README.md#install).
3. Run `just package`. Keep only the two current ZIPs and their two DLLs under `packages/`. Run `just verify` to compare them with a fresh build, then `just ci` for checks that need no game installation. Neither check refreshes the packages.
4. Run the [manual checks](testing.md) separately. With approval, commit the version, docs and packages together.

Publication is a separate step. With release approval, `just release` pushes the branch and annotated tag together. The [GitHub workflow](../.github/workflows/release.yml) checks the tag, changelog and both archives before publishing. Alpha and beta tags produce prereleases. If a push or upload fails, inspect the remote tag and any draft before retrying.
