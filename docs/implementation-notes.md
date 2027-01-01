# Working on Bruhthrrr

## Building on Windows

Install Git, PowerShell 7, [just](https://github.com/casey/just), the .NET 10 SDK and the .NET 8 runtime. Use Schedule I **0.4.9f5** for both runtimes.

1. Launch the IL2CPP game once with MelonLoader to generate the wrappers. Keep a separate copy of the matching Mono build’s `Managed` folder and the adjacent `globalgamemanagers` file.
2. For a new checkout, copy [example.build.props](../example.build.props) to `local.build.props`. Point both loader roots at the game directory and `MonoAssembliesPath` at the separate `Managed` folder. Leave deployment disabled. Keep this file and all game references local.
3. Run `just setup` to restore S1Interop 0.1.0 and prepare editor references. Open `Bruhthrrr.sln` with **DualRuntime / Any CPU**. Edit the shared C# source and run `just build`. The project uses S1API.Forked 3.3.0.

S1Interop [issue #5](https://github.com/ifBars/S1Interop/issues/5) can tie generated event repairs to one set of wrappers. The mod subscribes to managed S1API lifecycle events. The finish panel passes managed actions to S1API’s `EventHelper` for both button registration and removal. The mod calls no native event accessors, so the project excludes the unused repairs and keeps runtime validation. Review that exclusion before adding native event subscriptions or upgrading the compiler.

## The Chopper prefab

The bikers’ `Motorbike` has a seat and a scripted burnout but lacks player driving controls. [Motorcycle.cs](../Vehicles/Motorcycle.cs) copies the model from the registered `Motorbike_Chopper_V1` prefab onto an independent S1API clone of the Cheetah. This works before the bikers arrive in town. Their bikes, dialogue and schedules stay intact.

The Cheetah supplies all four road wheels, steering, suspension, drivetrain and brakes. Its wheels sit 1.64 m apart on a 2.784 m wheelbase. Moving them to match the bike destabilises the chassis. The model sits 0.704 m below the origin, measured at rest in Unity. The Cheetah’s model parent faces forward, so the Chopper needs only a local roll for lean.

At the end of `LandVehicle.Start`, `FitBody` takes the inertia tensor and its orientation from the live car after the game sets the centre of mass. It disables the shell meshes, enables the 0.54 × 0.85 × 2.32 m bike collision box and restores the measured inertia. Leaving Unity to recalculate inertia for just that box makes the vehicle turn much more abruptly. The parked wheel meshes are triggers so they cannot block the player beside an invisible car. The wider suspension can still encounter a kerb or step.

The clone retains the Chopper’s existing torque cutoff at 68 and reverse multiplier of 0.32. Without the cutoff the Cheetah curve continues to supply torque beyond its final key even in reverse.

The paint shop lines up the rear of every vehicle at the same point. [RepaintPreview.cs](../Vehicles/RepaintPreview.cs) centres the camera on the shorter bike once the shop opens.

Keep the native storage reference on the clone with zero slots and disabled trunk interactions. A loading dock registers a stopped bike as occupying the bay and reads its empty item list. Setting storage to null breaks that check.

### Biker finishes

Schedule I 0.4.9f5 has three textured Chopper finishes. V2 uses `Chopper_Paint02` with `paint02`, V4 uses `Chopper_Paint04` with `paint04` and V5 uses `Chopper_Paint05` with `paint01`. V1 and V3 are solid colours. The same material slots cover the tank, mudguard and front shocks across the variants.

[BikerFinish.cs](../Vehicles/BikerFinish.cs) reads the native URP texture, metallic and smoothness values into property blocks on the clone’s paint slots. Standard paint restores the original blocks. [FinishPanel.cs](../Vehicles/FinishPanel.cs) keeps the free selector separate from the regular shop’s paid `EVehicleColor` swatches. [Bodyshop.cs](../Vehicles/Bodyshop.cs) registers the same options through [Marco’s public category API](https://github.com/DooDesch-Mods/ScheduleOne-MarcosBodyshop#for-mod-authors).

Previews stay local. The host stores the installed variant by vehicle GUID in an S1API saveable. In a Steam lobby the host publishes the variant against each spawned bike’s FishNet object ID. Peers read the lobby value every half second, including after a late join. The base game keeps ownership of paint colours and vehicle saves. The finishes require no packaged textures or extra network prefabs.

## Saves and ownership

Keep **`voidmoose_bruhthrrr_chopper`** stable. Schedule I saves this code with the vehicle’s ID, position, rotation and paint. FishNet assigns prefab IDs in registration order, so [Core.cs](../Core.cs) registers the same type on every peer at startup, before looking for optional mods.

Chassis stores upgrades separately. Without Chassis, the game loads an owned Chopper with its stock handling. Use the Chassis tuning log for the saved upgrades on each bike.

## Jeremy’s menu

[Sales.cs](../Sales.cs) adds one listing on the host once the save loads and the prefab passes its checks. IL2CPP can show the donor name even when the prefab reports Chopper. [Patches.cs](../Patches.cs) uses the vehicle code in `ModifyChoiceText` and `ModifyDialogueText` to fix the row and confirmation.

`CheckChoice` checks delivery space. `ChoiceCallback` consumes the selection once, rechecks funds and space, then spawns the bike. The host verifies ownership before charging the buyer. A client cannot confirm delivery before payment, so only the host gets the listing.

## Riding

`LandVehicle.Start` and `OnDestroy` add and remove bikes from [Riding.cs](../Vehicles/Riding.cs). The seated animation supplies the pose. [Handlebars.cs](../Vehicles/Handlebars.cs) uses the game’s Final IK solver on each arm after steering and lean. The grips are relative to V1’s steering pivot. Remeasure them if the model changes.

[MotorcycleAudio.cs](../Vehicles/MotorcycleAudio.cs) assigns the bikers’ streamed `BurnoutSFX` clip to the clone’s three engine sources. The Chopper skips `VehicleSound.EngineStart` so the game's engine coroutine cannot start the full recording or write pitch and volume over the loops. The native handbrake and collision handlers still run. Startup and each throttle press play the first 0.8 seconds at 0.85× speed. The cutoff follows that playback rate so the recording stops before the tyre squeal.

[EngineLoop.cs](../Vehicles/EngineLoop.cs) alternates two sources for continuous playback. The idle section (33.66–34.71 s) plays at 0.85×. [EngineEnvelope.cs](../Vehicles/EngineEnvelope.cs) uses road speed and load to play the moving section (21.85–23.28 s) at 0.50–0.70×. Chassis pitch multipliers do not apply. All three sources share logarithmic distance attenuation. Relative to the rev, the idle section measures about 6.5 dB quieter and the moving section about 2 dB louder. The mix compensates for these differences before crossfading.

### Physics comparison for alpha.9

The isolated IL2CPP test used Unity’s 0.02 s physics step on a flat road, the game’s wheel colliders, suspension and friction settings, and the packaged `FitBody` method. It compared stock Cheetah physics, the Chopper, and a reconstruction of the alpha.8 setup. For each, run with standard settings and again with the recorded tuning multipliers. Check coasting, alternating turns, braking, sustained full lock, reverse, a one-sided bump, wet tyres and recovery from an initial tilt.

For the replay, hold each recorded steering angle, throttle and brake state until the next timestamp. Repeat from rest with opposite steering signs. The 47.7 s tuned run produced these results.

| Measurement | Previous setup | Cheetah | Chopper |
| --- | ---: | ---: | ---: |
| Peak absolute turn rate | 331°/s | 93°/s | 92°/s |
| Peak absolute frame roll | 15.2° | 4.1° | 3.9° |
| Time with two or fewer wheels grounded | 5.46 s | 0.24 s | 0.24 s |
| Final absolute frame roll | 15.2° | 0° | 0° |

The replay uses sampled controls and approximates upgrades. It omits traffic, the original terrain and collisions, live Chassis code, rendered animation and save loading. Keep the [in-game checks](testing.md) separate. The temporary fixture, game files and input log stay out of the repository.

### Steering and lean

As with the skateboard’s separate board model, lean is a local rotation on a child transform. The clone inherits steering lock and rate from the donor. The game and Chassis handle steering. [Cornering.cs](../Vehicles/Cornering.cs) animates the visible model and its attached seat. The local keyboard uses the direction of the horizontal input so holding A and W together gives the same lean as A alone. A controller uses the stick’s horizontal deflection. One signed pose drives up to 34° of model lean and 20.8° of fork rotation. The pose covers half the remaining distance every 50 ms. A full left-to-right change crosses upright in 50 ms. Dismount resets both transforms.

Only observers use the direction of replicated steering to estimate the pose. They ignore up to 3° left behind by the game's replication threshold.

With debug logging enabled, the local driver's `Cornering` line samples body motion and wheel state at up to 10 Hz. `speed` and `side` are local forward and lateral km/h. `yaw` is rotation about the vehicle’s up axis in degrees per second. `roll` is the frame’s signed roll in degrees. `lean` is the animation relative to that frame. `grounded` counts wheels using the game’s boolean `IsWheelGrounded()`. Front and rear slip are the maximum native drift intensity on each axle, including both longitudinal and lateral slip. The game clears these values below 8 km/h. `impact` indicates a collision recorded by VehicleSound within 0.25 seconds. Light contacts can go unreported.

The IL2CPP package check rejects direct calls to `WheelCollider.GetGroundHit`. Passing `WheelHit` through that wrapper caused a native crash during the first lean in alpha.2.

## Optional tuning on IL2CPP

`OnLateInitializeMelon` looks for DooDesch’s registered mods. Keep both DLLs out of the build and packages.

[Bodyshop.cs](../Vehicles/Bodyshop.cs) builds the Chopper’s **Lighting** menu from Marco’s existing xenon and underglow entries. Each peer registers the category. Reusing the entries preserves Marco’s prices, camera and purchase callbacks. Chassis handles previews, saving and synchronisation. The category filters apply only to the Chopper.

### Headlamp

[Headlamp.cs](../Vehicles/Headlamp.cs) checks the replicated headlight switch every frame, even while parked. The `Headlight_Round` material on the handlebars glows by default. A property block on that slot zeros emission when the switch is off. Turning it on restores the previous block and any selected xenon colour. This works without Chassis.

For xenon, the lens emission is capped at 4 and the lamp’s volumetric cone is disabled to reduce glare. The road light keeps its intensity. Leaving xenon restores the previous settings. Camera bloom and shared materials stay untouched.

[Xenon.cs](../Vehicles/Xenon.cs) hooks the Chassis xenon step only on 1.16.0 when the game lacks `OptimizedLight._Light`. It tries the original step first so a backported fix can run. Only a matching missing-getter exception on a Chopper activates the beam colour fallback. Other versions bypass the hook.

## Packaging a release

1. Start a feature release with `just bump minor alpha` or a fix with `just bump patch alpha`. Use `just bump alpha` or `just bump beta` to advance a prerelease and `just bump stable` to promote it.
2. Add one dated `## [VERSION] - YYYY-MM-DD` section to [CHANGELOG.md](../CHANGELOG.md). Its body becomes the GitHub release notes. For stable releases, cover changes since the last stable version. Update the [README download links](../README.md#install).
3. Run `just package`. It replaces older Bruhthrrr ZIPs after validating both new archives. Keep only those ZIPs and their two DLLs under `packages/`. Run `just verify` to compare them with a fresh build, then `just ci` for checks that need no game installation. Neither check refreshes the packages.
4. Run the [manual checks](testing.md) separately. With approval, commit the version, docs and packages together.

Publication is a separate step. With release approval, `just release` pushes the branch and annotated tag together. The [GitHub workflow](../.github/workflows/release.yml) checks the tag, changelog and both archives before publishing. Alpha and beta tags produce prereleases. If a push or upload fails, inspect the remote tag and any draft before retrying.
