# Testing the Chopper

Use a copy of a save with at least $15,000 online for two bikes. Allow extra for upgrades and keep cash on hand to test both payment methods. Record the game build, mod versions and Steam branch. Keep a copy of `MelonLoader/Latest.log` after each run.

Start on **IL2CPP** with MelonLoader, S1API.Forked and Bruhthrrr. Run the stock checks, then the [optional tuning checks](#optional-tuning-on-il2cpp). Finish on **Mono** with the stock checks only.

## Buy two bikes

- [ ] Talk to Jeremy twice before the bikers visit. Each time, look for one Shitbox at $5,000 and one Chopper at $7,500. Check both names on the confirmation screen.
- [ ] Cancel a purchase, try with too little money, then block all delivery spaces. Each attempt should leave the balance and vehicle count unchanged.
- [ ] Clear a space and double-click confirm. Expect one bike and one charge. Buy the second bike using the other payment method. Keep one stock for comparison.

## Ride and park

- [ ] On IL2CPP, start from a stop holding **A** as you press the gas. Repeat with **D**, then accelerate straight and steer after picking up speed. Repeat on the upgraded bike. Check that the game stays responsive through the first lean and subsequent reversals. With debug logging enabled, check for continued cornering lines after the first throttle rev.
- [ ] Mount with an item equipped. Check both hands on the grips at full lock from behind and from each side. Dismount and repeat.
- [ ] Listen for one rev on startup. Tap the gas during startup, twice in quick succession and again above 12 km/h. Each press should give a short rev that fades before the tyre squeal. Repeat while stationary to rule out wheel slip.
- [ ] Hold the gas, release, brake and reverse. Listen for clicks, repeated revs or overlapping sounds. Dismount mid-rev and restart. Check the FX volume slider and pause menu.
- [ ] Idle for ten seconds, accelerate to top speed and hold the gas there for at least a minute. Listen for a sustained motorcycle engine settling into cruise, then dropping in pitch when you coast. Pause and resume during each phase. Repeat with a pitch upgrade. Compare startup, throttle taps, acceleration, cruise, coasting and idle from the same camera position. A Chassis pitch upgrade should leave playback speed unchanged. Ride through a loading hitch, then dismount and remount. Check for car sounds, silence or squeal.
- [ ] Drive slowly into a loading bay, stop for several seconds, reverse out and repeat after reload. Check for no trunk prompt, no cargo slots and no `LoadingDock.SetOccupant` exception. Park a loaded car there afterwards and confirm its cargo is available.
- [ ] On a clear, level road, compare right and left turns under steady power, while coasting and while braking. Repeat at 25, 45 and 65 km/h. Hold steering through throttle release, then gently reapply power. Watch the path on the road and check for a sudden loss of turning or speed. Repeat with a quick reversal and a tight parking turn.
- [ ] With debug logging on, check `yaw` against the direction of the turn and compare `speed` with `side`. On a level road check for both brakes off and no impact when coasting. After straightening, check that `roll` returns to zero and all four wheels regain contact. Check a hill, a cambered side street and a kerb for persistent tilt or loss of steering after returning to level ground. Check the slip readings if the bike slides or stops. Repeat with steering and grip upgrades and with Chassis speed steering on and off.
- [ ] Park close to a wall and check the front tyre clearance while entering, dismounting and pushing the bike. Walk along both sides while parked and check that the hidden car does not block you. Approach a kerb with only one hidden wheel in its path and check that the chassis recovers. Check a partially obstructed dealership bay before buying.
- [ ] Drive the same route in a Cheetah and a Chopper on dry and wet roads. Compare acceleration past 40, braking distance and turn-in.
- [ ] Hold **A** while stationary, accelerate, coast, brake to a stop and reverse. The pose should hold at 34° throughout. Release **A** and check that the bike returns to upright without crossing it. Repeat with **D**.
- [ ] Try a partial controller turn, a full-lock U-turn, a curb and a slope. Check the far hand, wheel contact, tipping and rider clearance. Exit beside a wall and check the camera and player visibility.
- [ ] At night, rotate the camera to face the bike and tap **H** twice. The lens and road beam should switch together. Dismount with the lights off and inspect the parked bike. Repeat after a reload. Check the chrome bars, second bike, ordinary cars and visiting bikers for unintended changes.

## Save and rejoin

- [ ] Check for `Found 3 textured Chopper finishes`. With the host at the regular paint shop, preview Rally Blue, Charcoal and Ember. Check the tank, mudguard and front shocks. Leave without applying and confirm the previous colour and balance.
- [ ] Apply a different free finish to each bike. Reload, then restore Standard paint on one. Confirm the original colour, the other bike’s finish, the visiting bikers and the ordinary car paint menu. Buy a regular swatch over a finish and check for one repaint charge. Switch saves and check for leaked previews.
- [ ] Join a Steam host after a finish is installed. Check the same bike on both peers. A preview should remain local. Apply and remove a finish and verify both views after rejoining.
- [ ] At the paint shop, check that the whole bike fits above the swatches. Cancel and reopen with a car. Its camera should be unchanged.
- [ ] Repaint one bike and park the two apart. Reload the save. Check both colours, positions, ownership and the ability to ride each bike.
- [ ] Return to the menu mid-ride. Load a different save and listen for lingering audio.
- [ ] Join a host with matching mods. Only the host should see the Chopper for sale. Take turns riding. Watch the other rider’s hands, lean and headlight switch from the roadside. Listen for revs, disconnect mid-ride and rejoin.

## Optional tuning on IL2CPP

Keep the same Bruhthrrr DLL and restart the game between runs. Check the log before spending money. If a tuning hook reports a warning, keep the log and investigate before buying parts.

| Installed alongside Bruhthrrr and its requirements | Expected behaviour |
| --- | --- |
| Neither tuning mod | The stock bike drives and needs no tuning mod |
| Chassis 1.16.0 and its dependencies | Chassis applies the saved upgrades on mount or load |
| Add Marco’s Bodyshop 1.5.0 and its dependencies | Marco’s registers `bruhthrrr_finishes` and `bruhthrrr_lighting` |

### Garage and handling

- [ ] Open **Biker Finishes** at Marco’s as both host and client. Preview a finish, back out, apply another and check both peers. Restore Standard paint before trying metallic paint. Check that no finish category appears on cars. Repeat after removing both optional mods using the regular paint shop.
- [ ] With Chassis alone, try a saved bike and a new one. Compare low- and high-speed steering with the stock run. Check the rider’s hands, camera, horn and save/load.
- [ ] With both mods, open Marco’s with a Chopper and then a car. On the Chopper, **Lighting** replaces **Lights & Looks**. Ride Height, Hydraulics, Suspension, Trunk and Nitro should be absent. The car should keep its usual menu, including rims and tint. Cancel a paint preview and check the camera.
- [ ] Try engine, brakes, transmission, turbo, steering, weight, tyres, paint and horn on one bike. Watch for floating tools or visible car parts during installation. Check wet and dry handling, reverse, braking and full lock. The second bike and a Cheetah should be unchanged.
- [ ] With `DebugLogs = true`, hold **W + A** at speed. Release only **W**, coast through the turn and then release **A**. Repeat to the right and with a controller. Compare `axis` and `lean` on the stock and tuned bikes. The keyboard axis changing from −0.71 to −1 should leave the held pose unchanged. A half stick should give about 17°.
- [ ] On each bike at 40 and 60 km/h, hold a turn, briefly tap the opposite direction and let go. Repeat both ways with steering, transmission and grip upgrades. Check that the bike returns to upright without crossing it after release. Hold the same turn on flat roads and over kerbs. Check that suspension travel leaves the logged lean unchanged. Alternate left and right rapidly without pausing at centre. Check that the fork, hands and rider change sides together. Dismount mid-turn and check that the bars and bike centre. Remount and repeat.

### Lights

- [ ] At night, preview two xenon colours and cancel. Check the beam, lens, switch state and balance against their starting values.
- [ ] On Chassis 1.16.0 with the missing getter, expect one `Using Chopper xenon fallback` message on the first failed xenon step. Check for repeated errors during paint previews. A working Chassis renderer should run without the fallback message.
- [ ] Install blue xenon and preview orange. View the lamp head-on and from both sides. The glare should leave the handlebars visible. Cancel and check that blue returns. Toggle **H** quickly on the road. The lens should go dark and return to blue with the beam.
- [ ] Try each underglow placement. Check for floating strips, light bleed and misplaced camera shots. Ride through a bend and inspect both bikes.

### Reload and remove the optional mods

- [ ] Save with upgrades installed. Restart with both mods, load the save and check the parts, lights and handling. Look for the Chopper’s `tuning key(s) from the save` line in the Chassis log.
- [ ] On a separate save copy, restore stock parts and lights. Compare with the untouched Chopper. Switch saves and reopen Marco’s menu. In co-op, check a client upgrade purchase, driver swap and rejoin.
- [ ] Close the game. Remove Marco’s Bodyshop and Chassis, leaving Bruhthrrr and its requirements installed. Load a copy of the upgraded save. Look for `Chassis absent` and an owned Chopper at the saved position. Mount, ride, toggle the headlight and dismount.
- [ ] Compare steering and acceleration against the stock bike on the same route. Check the tuning multipliers for each vehicle ID in the Chassis log.

## Check the downloads

- [ ] Follow the [packaging steps](implementation-notes.md#packaging-a-release). Each ZIP should contain only its matching DLL under `mods/`.
- [ ] Try each archive on a clean installation, IL2CPP first. Check an independently generated IL2CPP wrapper set for runtime validation or patch errors.
- [ ] Use simulated release tests for tag, changelog and upload failures. After an authorised release, check both downloads and the prerelease flag on GitHub.
