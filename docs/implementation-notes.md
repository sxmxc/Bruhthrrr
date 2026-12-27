# Implementation notes

## Evidence and build

This is a static inspection of owned 0.4.9f5 files. ILSpy and Cecil were used on Mono, generated IL2CPP signatures and the installed S1API package. UnityPy read serialized components, transforms, cross-file references, materials, audio metadata and animation events. The dealer sign was checked locally. No game binaries, source dumps or exported assets belong in the repository.

The IL2CPP loader log identifies Unity 2022.3.62f2, MelonLoader 0.7.5 Open-Beta and S1API 3.3.0. The older independent Mono set has 0.4.8f10 metadata. Its Assembly-CSharp version also reads 0.0.0.0 and the main vehicle method names overlap. That alone cannot identify the game patch. The selected independent set has 0.4.9f5 metadata and a different module ID. Setup uses the LabRats reference overrides, checks adjacent game metadata when available and validates the generator’s GameAssembly hash on independent builds. The active wrapper set has a local Polyfill backup. The relevant vehicle and seller methods also exist in that original wrapper. Fresh stock wrappers still need a separate run.

The [3.3.0 release](https://github.com/ifBars/S1API/releases/tag/v3.3.0) documents custom vehicle types and upstream testing on 0.4.8. Compilation against these 0.4.9f5 inputs establishes API availability only. The default editor snapshot is separate from build references. The solution retains DualRuntime, with no deployment targets.

## Bikers and resource lifetime

`ScheduleOne.SpecialCustomers.SpecialCustomerManager.SpawnCamp(SpecialCustomerData)` instantiates the group’s CampPrefab, initializes activities, enables the camp container and spawns it on the network. Departure stops activities and despawns the camp. The serialized biker definition is SCD_Bikers. Its arrival sequence uses a cutscene. BikerIntro has fade and end events. No player driving code was found in the cutscene or bike.

`ScheduleOne.Vehicles.Motorbike` derives from FishNet NetworkBehaviour and implements IProp. The standalone V1 root has NetworkObject, NetworkTransform, a Rigidbody, four box colliders under Colliders, NavMeshObstacle, impact/damage components, MotorbikeBurnout and a headlight. It can fall over and reposition. The NPC access and sitting points belong to AvatarSeat. It has no LandVehicle, VehicleSeat, native drive-wheel arrays, WheelCollider pair or vehicle camera. MotorbikeBurnout uses a temporary pivot and cosmetic rear wheel rotation. This is a physics prop with scripted behavior.

Five standalone Motorbike_Chopper_V1 through V5 roots are referenced by FishNet DefaultPrefabObjects in sharedassets1. The camp also has nested copies. Variants share a basic frame with visual differences. `Motorcycle.FindSource` looks through the spawnable prefab table once, with a loaded-resource fallback restricted to a non-scene V1. No camp spawn or visit is requested. The source seat and hub transforms supply coordinates. Only the Motorbike_Chopper model subtree is cloned. No live prop, NPC controller, burnout joint or second NetworkObject becomes part of the purchased vehicle.

## Native foundation and tuning

Approach C uses `S1API.Vehicles.VehicleRegistry.RegisterType(VehicleTypeDefinition)` at Melon initialization in stable order on all peers. The API applies the definition at VehicleManager.Awake, clones the inactive donor once, runs OnBuild and registers the network prefab and vehicle code. Its name patch supplies Chopper in place of the donor’s localized name. FishNet activates the spawned copy. S1API retains its template even after a build callback exception, so the dealership requires the completed template identity, price and display name. A broken build could still affect an existing save. Exit without saving if construction fails.

The serialized vehicle prefabs give the following baselines. Speeds are native TopSpeed values, before HUD scaling.

| Vehicle code | Price | Speed |
| --- | ---: | ---: |
| shitbox | 5,000 | 35 |
| **voidmoose_bruhthrrr_chopper** | **7,500** | **40** |
| veeper | 9,000 | 40 |
| bruiser | 12,000 | 40 |
| dinkler | 15,000 | 45 |
| hounddog | 25,000 | 50 |
| hotbox | 30,000 | 50 |
| cheetah | 40,000 | 60 |

The Shitbox has four seats, five storage slots, four driven wheels, two steering and two handbrake wheels. The bike keeps the native 1,200-unit donor mass and suspension. Four hidden contact points span a 0.56 m track at the two visible hubs. LandVehicle applies per-wheel torque and its low-speed turnover helper counts at least two ungrounded wheels. Removing two contacts would change both. Steering tapers from 34 to 12 degrees. The motor curve falls from 255 to zero at 40, with native reverse gearing scaled to 0.32. This is a nominal target, not a downhill speed limiter. The lower center of mass, compact body collider, pushers, obstacle and service trigger replace the car footprint. The donor mesh colliders and trunk interaction are disabled. There is one driver slot and no accessible storage. No stunt, balance or damage simulation is added.

`LandVehicle.Hovered` and `Interacted` use ownership and free capacity. Its MonoState handles player controls, driver authority and camera transitions. Native UpdateThrottle reads GameInput.VehicleDriveAxis, steering reads MotionAxis and the handbrake and light toggle use vehicle bindings. Exit uses native clearance checks at the two closer points. If all exits are blocked the game falls back to the first candidate. Native CanBeRecovered, RecoverVehicle, collision and out-of-bounds routines remain in place.

The serialized model faces opposite the prop root. Its rear hub is at local z −1 and its seat maps to z −0.322. Riding tracks only begun Choppers, spins the two visual wheels from signed speed and turns the fork. Lean is visual, capped at 13 degrees. The camera uses the donor VehicleCamera with a closer origin and follow offsets. VehicleLights controls a centered donor headlight and brake source. Beam alignment and clipping need playtesting.

## Rider and lifecycle

RevingBehaviour uses `IsMotorbikeSitting`, also present in the serialized AvatarAnimator. `AvatarAnimation.SetSeat` requires NPCMovement and cannot safely be used on the player. Player.EnterVehicle normally hides the avatar. Riding uses the existing avatar’s animation boolean, third-person visibility and the mounted driver transform with the native scaled 0.825 m sitting offset. Hands and feet rely on the clip. No shared controller edits or replacement avatar are made. Player.ExitVehicle and CurrentVehicleChanged handle reparenting. Dismount clears the pose and restores local visibility. Vehicle destruction and S1API pre-load and pre-scene-change callbacks stop the presentation and request native exit if necessary.

## Audio investigation and implementation

- `RevingActivity` holds a list of props, picks an upright free seat and sends its index. `RevingBehaviour` starts `Motorbike.BurnoutController.BeginBurnout()` after a 1.1 s delay. EndBurnout stops it on completion or interruption. The configured timer is 36 seconds. The NPC animator does not fire the sound. Motorbike_StandingStill has no animation events.
- On all ten inspected standalone and camp roots, the sole AudioSource points to **BurnoutSFX**. The V1 MotorbikeBurnout._burnoutAudio reference resolves to the co-located ScheduleOne.Audio.AudioSourceController. The source is 3D, non-looping, play-on-awake off, min/max distances 5/100. The clip is about 35.53 s, mono, 44.1 kHz, streamed. The beginning rises in level within the first second and the later signal varies substantially. The inspection was numerical, without listening or writing an audio file.
- A clip-name survey across the global, resource and shared asset files also found Bikers_Intro_Final and Bikers_DealSFX_Final. Neither was wired as an engine. No separate motorcycle idle, acceleration, coast, ignition, shutdown or seamless drive loop was identified. The full performance would repeat a burnout at cruise. Reusing the prop component would run physics and effects unrelated to driving.
- **Hybrid audio (D).** On the inactive clone, MotorcycleAudio reads the underlying AudioSource directly because the controller’s cached source is assigned in Awake. One additional child per vehicle uses the donor engine child’s FX controller, the biker clip, no looping, full 3D blend and 3/48 distance settings. No game resource is edited or included in the mod. The native controller handles pause, MainGameMixer routing and volume settings.
- A fresh forward throttle demand of at least 45% below 12 native km/h starts a brief rev. The envelope attacks smoothly, fades over the end of a 1.55 s window and stops early on braking, release, reverse or dismount. Rearming requires a release below 12% and a five-second cooldown. Holding the throttle at a standstill cannot restart it. The per-bike control uses actual currentThrottle locally. Remote clients estimate load from smoothed change in replicated speed. The rev is a local effect on each peer. It does not send additional network messages.
- `ScheduleOne.Vehicles.Sound.VehicleSound` attaches to native vehicle start, handbrake and collision callbacks. EngineStartSource plays car-engine-start-44357. EngineIdleSource and EngineLoopSource retain the donor’s looping idle and med_off. StartUpdateVolume uses absolute Speed_Kmh / TopSpeed and pitch and volume curves, with MoveTowards transitions and a fade to silence on vacancy. It has no separate throttle, RPM, gear-change or shutdown sample in the inspected code. The mod smoothly adjusts its multipliers with engine load, reducing the bed during the rev. The old 1.18 pitch setting is reserved for missing biker audio. Native tire drift, handbrake and momentum-dependent impact sounds remain separate.
- No audio-specific Harmony patch or native event subscription is added. Playback state belongs to each Riding instance. A release fades the extra layer, teardown stops it and native sources die with the vehicle. Listening tests are essential for the blend, onset, falloff, fade and stream latency.

## Sales, saves and co-op

The sign texture reads **Hyland Auto**. Jeremy Wilkinson’s seven serialized listings use `Jeremy.DealershipListing.vehicleCode`. The display signs are separate VehicleSaleSign components. No showroom vehicle is replaced. `DialogueHandler_VehicleSalesman.ModifyChoiceList` orders listings by prefab price and links VEHICLE_CHOICE to CONFIRM. Native CheckChoice checks online balance even at selection, then the selected payment source. The game’s ChoiceCallback normally debits before `Dealership.SpawnVehicle(string)` picks a random one of four points and requests a server spawn.

After load, Sales adds a single listing on the host. Harmony patches only LandVehicle.Start (postfix), LandVehicle.OnDestroy (prefix), DialogueHandler_VehicleSalesman.CheckChoice(string, out string) (postfix) and ChoiceCallback(string) (prefix). The latter consumes one selection for BUY_CASH or BUY_ONLINE. It checks a clear box at a native point and rechecks authority, prefab and balance. `VehicleManager.SpawnAndReturnVehicle(string, Vector3, Quaternion, bool)` spawns and registers the owned vehicle. The mod checks the result before ChangeCashBalance or CreateOnlineTransaction and removes an unconfirmed vehicle on payment exceptions. Native money calls do not provide a distributed transaction or acknowledgement. Other choices and cancellation stay native.

The host saves PlayerOwnedVehicles via GetSaveString. VehicleData contains GUID, VehicleCode, Position, Rotation, Color, contents and spray data. VehiclesLoader and VehicleLoader use `SpawnAndLoadVehicle(VehicleData, string, bool)` and LandVehicle.Load. There is no parallel ownership record. S1API’s missing-code guard skips absent vehicle types and warns that saving drops them. Use backups.

VehicleDetector matches the retained boundingBox. VehicleModMenu.Open and ColorClicked preview through ApplyColor. Confirm uses the normal online repaint transaction (default $100) and SendOwnedColor. VehicleColor.BodyMeshes points only to Chopper_Paint slots on the tank and mudguard. VehicleColor.ApplyColor instantiates per-slot materials. Verify tint and synchronization in both runtimes.

FishNet’s prefab IDs depend on identical registration order. Native seat RPCs, NetworkTransform, driver ownership, OnSpawnServer seat updates and owned-color replication remain responsible for co-op. The inspected seat server RPC forwards assignments without an independent reservation check. Simultaneous entry is a test risk. Purchases are host-only because the ordinary client callback cannot confirm the resulting vehicle before debit. No multiplayer compatibility claim is made.

## Portability

The untouched S1Interop 0.1.0 baseline planned 184 accessor repairs. The resulting module initializer called both runtime validation and event repair installation, including a UnityEngine.AudioModule MVID and SHA-256. The mod subscribes only to managed S1API lifecycle events. Native VehicleSound wires its own callbacks. Following OnMyTerms and LabRats, ExcludeUnusedEventRepairs filters only the generated repair source after lowering. See [issue #5](https://github.com/ifBars/S1Interop/issues/5). Planning messages remain expected. Verification inspects final IL for repair types and calls, wrapper identity strings, native event calls and the presence of the standard runtime validation call. A fresh installation with independently generated wrappers remains necessary.
