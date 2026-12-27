# Testing the Chopper

Use a copy of a save with at least $15,000 online. Start on IL2CPP, then repeat on Mono. Record the game build, mod version and any errors from `MelonLoader/Latest.log`.

## Buy a bike

- [ ] Talk to Jeremy twice before the bikers visit. Each time, look for one Shitbox at $5,000 and one Chopper at $7,500. Select each and check the name on the confirmation screen.
- [ ] Cancel a purchase, try with too little money, then block all delivery spaces. Check your balance and the lot after each attempt.
- [ ] Clear one space and double-click confirm. You should get one bike and pay once. Try both payment methods across two purchases.

## Ride it

- [ ] Mount with an item equipped. Look from behind and from both sides while turning fully left and right. Both hands should follow the grips. Check again after dismounting and getting back on.
- [ ] Wait at idle. You should hear one biker rev on startup. Tap the gas during startup, twice in quick succession and again above 12 km/h. Each press should produce a short rev that fades before the tire squeal. Try this while stationary to rule out wheel slip.
- [ ] Hold the gas, release, brake and reverse. Listen for clicks, repeated revs or overlapping sounds. Dismount mid-rev, then restart. Check the FX volume slider and pause menu.
- [ ] Drive the same straight and corner in a Cheetah and a Chopper. Compare pickup past 40, braking distance and turn-in on dry and wet roads. Check for tipping at full lock.
- [ ] Hold A or D through a long bend at 20 and 40 km/h, release, reverse direction, brake to a stop, then back up. Compare the deeper lean against alpha.2 with the same steering input. Check sustained lean, smooth recovery, very little lean in reverse and no lean at rest. Try a partial controller turn and a full-lock U-turn. Check the far hand, wheel contact, tipping and rider clearance.
- [ ] With `DebugLogs` enabled, compare the `Cornering` lines at the same speed before and after buying transmission and steering parts. Check the view from a second player standing nearby as well.
- [ ] At night, face the Chopper and toggle H twice. Check that the lens goes dark with the road beam and lights back up immediately. Repeat while parked after dismounting, after loading a save and from another player’s view. Verify the chrome bars and the other bike remain unchanged.
- [ ] Try a curb, a slope, a tight turn and an exit beside a wall. Check lights, wheel motion, camera clearance and your view on foot.
- [ ] Check that the other bike, ordinary cars and visiting bikers still look and sound right.

## Save and rejoin

- [ ] Open the paint shop with a Chopper. Check that the whole bike fits above the swatches. Cancel and reopen with a car. Its camera should be unchanged.
- [ ] Repaint one bike and park the two apart. Reload the save. Check both colors, positions, ownership and the ability to ride each bike.
- [ ] Return to the menu mid-ride. Load a different save and listen for lingering audio.
- [ ] Join a host with matching mods. Only the host should see the Chopper for sale. Take turns riding, watch the other rider’s hands and listen from the roadside. Disconnect mid-ride and rejoin.

## Optional tuning on IL2CPP

Keep the same Bruhthrrr DLL for all three runs. Restart the game between stages and keep a copy of each run’s log. Use a separate save copy before buying upgrades.

1. **Bruhthrrr with its usual requirements.** Leave both optional mods out. Look for `Chassis absent` in the log. Check the purchase, ride, repaint and reload steps above. Note how the bike steers at low and high speed.
2. **Add Chassis 1.16.0 and its dependencies.** Look for `Chassis steering and gearing enabled`. Check the same bike and a new one. With stock parts both should steer as before. Check rider pose, hands, camera, horn and save/load.
3. **Add Marco’s Bodyshop 1.5.0 and its dependencies.** Look for `Marco's Bodyshop Chopper restrictions enabled`. If either integration logs a warning, stop before buying upgrades and keep the log.

- [ ] Open Marco’s garage with a Chopper and a car in turn. Only the Chopper should hide Ride Height, Hydraulics, Suspension, Trunk, Lights & Looks and Nitro. Check the camera and cancel a paint preview.
- [ ] Only the Chopper should show **Lighting** with xenon, underglow colours, placement and stock choices. Confirm the regular car menu still has rims and tint. At night, preview two colours, back out and check that the original beam, lamp face, switch state and balance return.
- [ ] On Chassis 1.16.0 with the missing getter, expect one `Using Chopper xenon fallback` line on the first failed Chopper xenon step. Check for repeated errors during paint previews. A fixed Chassis build should use its own beam with no fallback log.
- [ ] Preview orange over installed blue at Marco’s. Look straight at the headlamp and then from either side. Compare the halo and glare with alpha.2. Cancel and confirm blue returns. At night check the light on the road, switch the lamp off and on quickly, confirm the lens goes dark and returns to the installed colour, then select stock and compare with an untouched Chopper.
- [ ] Buy xenon and underglow, switch the lights off and on, try each neon placement, ride and lean, then save and reload. Check for floating strips, light bleed, misplaced camera shots and changes to a second bike. Restore stock and verify both lights. Repeat as a client and check what the host sees.
- [ ] On one of two bikes, try engine, brakes, transmission, turbo, steering, weight, tires, paint and horn. Watch the installation effects for tools floating beside the wheels or visible donor parts. Check dry and wet handling, reverse, braking and full lock. Check the other bike and a Cheetah stay unchanged.
- [ ] Reload, check the upgrades, restore stock and repeat the ride. Reopen Marco’s menu after switching saves. In co-op with matching mods, check a client purchase, driver swap and rejoin.
- [ ] Repeat the stock checks on Mono without either optional mod.

## Check the downloads

- [ ] Run `just package` and `just verify`. Run `just ci` without game files. Verify that each ZIP has only its matching DLL under `mods/`.
- [ ] Try each archive on a clean installation. Check an independently generated IL2CPP wrapper set for runtime validation or patch errors.
- [ ] Use the simulated release tests for tag, changelog and upload failures. After an authorized release, check both downloads and the prerelease flag on GitHub.
