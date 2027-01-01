# Changelog

## [Unreleased]

## [1.2.0] - 2027-01-01

- The Chopper uses the bikers’ engine recording for startup, idle, acceleration and cruising. Ease off the throttle to hear the engine note drop.
- Rebuilt the Chopper on the Cheetah chassis. Steering, suspension and brakes follow the game’s vehicle controls. The bike and rider lean together as you steer, including while coasting. The hidden wheels can still catch kerbs outside the visible tyres.
- Added three free finishes at the regular paint shop and Marco’s Bodyshop. Preview Rally Blue, Charcoal or Ember, or return to Standard paint to show your saved colour. Each Chopper remembers its own finish.
- Co-op riders can see partial lean. Buying a regular paint colour clears the finish even when a client makes the purchase.
- Fixed loading bay errors on the trunkless Chopper. Hyland Auto now checks clearance around the wheels and rejects repeated purchase confirmations.

Gameplay is unchanged from 1.2.0-alpha.11.

## [1.2.0-alpha.11] - 2027-01-01

- Paid paint changes now clear the biker finish on the host, including purchases by co-op clients. Clients can preview a colour and cancel without losing the finish.
- Other players now see partial lean when you steer gently. Local handling is unchanged.
- Fixed a gap in engine sound after pausing during a rev.
- Hyland Auto checks clearance for the hidden wheels. The mod checks the donor before converting it and skips rider setup if construction fails.
- Marco’s original lighting controls stay available if the Chopper Lighting menu fails to register.

## [1.2.0-alpha.10] - 2027-01-01

- Fixed a parked Chopper launching or spinning on load. The bike now gets its rotational inertia from the complete Cheetah before switching to the narrow collision body, even when the game has physics paused.

## [1.2.0-alpha.9] - 2027-01-01

- Rebuilt the Chopper on the Cheetah chassis. Removed the narrowed wheel spacing, roll lock, custom balance and gearing conversion. Steering, suspension, tyres and brakes come from the same vehicle.
- Kept the motorcycle’s narrow collision body and existing reverse limit. The hidden wheels follow the Cheetah’s wider track, so they can pick up a kerb outside the visible tyres.
- Aligned the model, rider and lean with the new chassis. The vehicle code, paint and upgrade ownership stay the same.

## [1.2.0-alpha.8] - 2027-01-01

- Locked roll on the Chopper’s hidden frame. The frame can still pitch over hills and turn with the road wheels.
- The bike, rider, front fork and handlebars now lean and steer together. Reversing direction brings the pose through upright in about 50 ms. Dismounting also centres the bars.
- Added frame roll to the optional driving log.

## [1.2.0-alpha.7] - 2027-01-01

- Restored the hidden chassis’s original wheelbase and wet and dry tyres. Lowered its centre of mass to reduce wheel lift in hard turns. The Chopper keeps its narrow footprint, Cheetah power and brakes, and input-only visual lean.
- Extended the dealership clearance check for the parked front wheels.
- Expanded the optional driving log to show sideways motion, turn rate, brake state, ground contact, tyre slip and recent impacts.

## [1.2.0-alpha.6] - 2027-01-01

- Removed the Chopper’s steering angle and steering rate overrides. Left and right input now tilt the visible bike and rider independently of speed, throttle and upgrades. Holding a direction keeps the same lean through coasting, stopping and reversing.
- Slowed startup, throttle revs and the driving loop. Restored the biker recording’s separate idle section and matched its level to the rev. Chassis pitch upgrades no longer speed up the recording.

## [1.2.0-alpha.5] - 2027-01-01

- Removed Bruhthrrr’s steering overrides and periodic Chassis upgrade checks. The Chopper turns more gradually and the rider follows the front wheel through coasting turns and reversals.
- Matched the engine loop to the startup and throttle revs. Idle, cruising and acceleration now use one continuous note with shared volume and distance settings.

## [1.2.0-alpha.4] - 2027-01-01

- Replaced all three Chopper engine clips with the bikers’ recording. Long rides and remounts can no longer switch back to car audio. Lowered the driving note to match the startup and throttle revs.
- Removed the suspension correction that could double the displayed lean or cancel it mid-turn. The bike and rider now straighten together at a limited rate.
- Kept presentation errors from forcing a dismount. Blocked stale Chopper purchase confirmations from charging the player through the regular vehicle purchase path.
- Preserved Marco’s lighting menu callbacks when opening and leaving the category.

## [1.2.0-alpha.3] - 2027-01-01

- Fixed an IL2CPP crash when the Chopper began leaning, including while pulling away with steering held. The bike now estimates body roll from the wheel positions the game already calculates.

## [1.2.0-alpha.2] - 2027-01-01

- Added three free Biker Finishes for the Chopper. Preview Rally Blue, Charcoal and Ember at the regular paint shop or in Marco’s Bodyshop. Select Standard paint to show the bike’s original colour again.
- Each bike keeps its own finish in the host’s save. In Steam co-op the host can use the regular paint shop, and players can request finishes through Marco’s on IL2CPP.

## [1.2.0-alpha.1] - 2027-01-01

- The Chopper now uses the bikers’ engine recording for idle, acceleration and cruising. Letting off the gas lowers the engine note. The game’s car engine remains available if the recording fails to play.
- Fixed a lean overshoot after quick steering corrections. The bike accounts for body roll on the road, and other riders should see it straighten after a turn.
- Steering upgrades retain their low-speed benefit and taper back to the stock limit at 60 km/h.
- Fixed an error when a loading bay detects a Chopper. The bike still has no usable trunk.

## [1.1.0] - 2026-12-27

- The Chopper turns tighter at low speed and holds its lean through long bends. It banks up to 34° and eases upright when you let go.
- The headlamp goes dark when you switch it off. Xenon headlights have less glare head-on and still light up the road.
- On IL2CPP, you can tune the Chopper at [Marco’s Bodyshop](https://github.com/DooDesch-Mods/ScheduleOne-MarcosBodyshop/releases/tag/v1.5.0) with [Chassis](https://github.com/DooDesch-Mods/ScheduleOne-Chassis/releases/tag/v1.16.0). Open **Lighting** for xenon headlights and underglow. Both mods are optional.

Your saved Chopper stays rideable if you remove both tuning mods and keep Bruhthrrr installed. Gameplay is unchanged from 1.1.0-beta.2.

## [1.1.0-beta.2] - 2026-12-27

- Fixed the Chopper’s headlamp lens glowing with the headlights off. Switching the lights back on restores the stock glow or selected xenon colour. The fix works with or without Chassis.

## [1.1.0-beta.1] - 2026-12-27

- Increased the Chopper’s lean through ordinary turns, with a new maximum of 34°. Steering, grip and reverse lean are unchanged.
- Reduced xenon lens brightness and disabled the visible cone of light in the air while xenon is active to reduce head-on glare. The headlight still illuminates the road. Switching back to stock restores the original effect.

## [1.1.0-alpha.2] - 2026-12-27

- Hold a turn to maintain the Chopper’s lean. The bike banks up to 26°, eases upright on release and leans very little in reverse. Low-speed steering lock is now 36°.
- Added a Chopper-only Lighting menu for xenon headlights, underglow colours and placement in Marco’s Bodyshop on IL2CPP. Chassis and Marco’s Bodyshop remain optional.
- Added a fallback for the missing headlight getter in Chassis 1.16.0 on Schedule I 0.4.9f5. Other vehicles retain their usual lighting behaviour.

## [1.1.0-alpha.1] - 2026-12-27

- Added optional Chassis steering and gearing support on IL2CPP. The Chopper keeps its original steering limit at full lock.
- Marco’s Bodyshop hides Ride Height, Hydraulics, Suspension, Trunk, Lights & Looks and Nitro for the Chopper. Grip and drift tires remain available.
- Both mods are optional. This alpha needs in-game testing with and without them.

## [1.0.0] - 2026-12-27

Buy the Chopper from Jeremy at Hyland Auto for $7,500. It seats one, uses the Cheetah’s tires and torque curve, and revs on startup and when you hit the gas. The paint shop can repaint the tank and rear mudguard.

Gameplay is unchanged from 0.1.0-alpha.3. Co-op is still experimental, and only the host can buy a bike.

## [0.1.0-alpha.3] - 2026-12-27

- Centered the repaint camera on the Chopper and zoomed in.
- Cut the tire squeal from the end of the startup and throttle revs.
- Switched to the Cheetah’s torque curve and tires. The Chopper keeps pulling past 40.

## [0.1.0-alpha.2] - 2026-12-27

- Fixed the $7,500 Chopper appearing as a second Shitbox at Hyland Auto.
- Both hands now follow the handlebars when steering.
- The biker rev plays on startup and on each press of the gas, including at cruising speed.
- MelonLoader now shows registration, purchases, mounting and the first throttle rev with debug logging off.

## [0.1.0-alpha.1] - 2026-12-27

Buy a one-seat Chopper from Jeremy at Hyland Auto for $7,500. It uses the bikers’ model and rev sound, the game’s driving controls and the usual paint shop.

This alpha targets Schedule I 0.4.9f5 on IL2CPP and Mono. Only the host can buy a bike in co-op. Back up your save before installing and keep the mod installed while you own a Chopper.
