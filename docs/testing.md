# Test checklist

Start with an expendable copy of a save. Repeat on IL2CPP first, then on a matching Mono game. Record game patch, loader, API, mod version and peer role. Check the MelonLoader log after each section. Enable `Bruhthrrr / DebugLogs` for source, rev clip, registration, listing, purchase, spawn, ownership and mount diagnostics. An unchecked item is unverified.

## Resources and dealership

- [ ] Load without visiting bikers. Confirm one Chopper appears at Hyland Auto before any visit and on repeated talks with Jeremy. Confirm all seven original vehicles remain purchasable.
- [ ] Check the $7,500 price and confirmation name. Cancel, then try insufficient funds and a last-minute balance change. Confirm no deduction and no delivery. Try each payment option offered.
- [ ] Block one delivery spot and then all four. Confirm fallback to a clear spot or a disabled choice. Block the last free spot after confirmation opens and check balances again.
- [ ] Buy a bike and double-click confirm. Check exactly one debit and one owned vehicle. Buy a second one after clearing the spot. Check one rider and no trunk.
- [ ] Let bikers arrive, sit, rev and leave. Check their appearance, sound and knock-over behavior. The purchased bikes should remain.

## Riding and presentation

- [ ] Approach from both sides while holding an item. Check ordinary interaction range, prompt, inventory lock, driver occupancy, exit and prompt restoration.
- [ ] Use rebound inputs and a controller where supported. Accelerate, turn slowly, reach cruising and top speed, release, brake, handbrake, reverse, park and restart.
- [ ] Check narrow streets, slopes, curbs, ground contact, suspension, fixed objects, parked stability and recovery after tipping. Check for hidden donor collisions and spinning or bouncing.
- [ ] Inspect rider orientation, seat height, hands, feet, leg clearance, steering, wheel spin, visual lean, beam and brake lights from several angles. Look for any visible car meshes.
- [ ] Check the follow camera, orbit, road visibility, transitions, wall clipping and normal first-person view after exit.
- [ ] Dismount beside a wall and on a slope, repeat rapidly, then test incapacitation, disconnect and unload while mounted. Check avatar, camera, control and audio restoration.

## Listening pass

- [ ] Mount in quiet surroundings. Listen for a single start and a stable idle. Wait without touching the throttle. There should be no repeating rev.
- [ ] Pull away gently and firmly. Listen for the brief biker recording fading into the continuous engine. Check response to a throttle blip, holding the throttle still and repeated presses during the five-second cooldown.
- [ ] Cruise, accelerate to maximum speed, release, brake and reverse. Listen for smooth pitch and volume, no abrupt jumps, clicks, unintended burnouts or overlapping revs. Check handbrake, skid and impact effects.
- [ ] Dismount mid-rev and after cruising. Wait for silence, remount repeatedly and check that volume does not accumulate.
- [ ] Compare two nearby Choppers, a normal car and a camp bike. Listen from both sides, walk away, change FX and master volume and pause/resume. Check spatial direction, attenuation and independence.
- [ ] Listen to a remote player starting, pulling away, cruising and dismounting. Compare the reaction to remote movement with local throttle. Test a late join during a ride.
- [ ] Save, reload, revisit both bikes, then return to the main menu during playback. Check for stuck sources or new exceptions. Record whether the donor startup and continuous loops need retuning.

## Paint and persistence

- [ ] Use the ordinary paint shop, preview multiple colors and cancel. Confirm no charge or retained preview. Buy a color and check one native payment and only tank and mudguard changes.
- [ ] Compare the other bike, a car and visiting biker paint before and after. Check tires, chrome, seat, engine and lights.
- [ ] Move and rotate each bike away from delivery. Sleep, save, reload and restart the game. Confirm correct number, ownership, positions, orientations, colors and ability to remount.
- [ ] Load a different slot and return. Check no shared registration, listing, audio or ownership leaks. Test removal only on a disposable copy and avoid overwriting the original.

## Co-op

- [ ] Use identical mod sets and load order. Confirm only the host can order. Check host debit, one network spawn, no client motorcycle listing and unchanged client car sales.
- [ ] Test driving on both peers, remote pose, simultaneous mount attempts, handoff, disconnect while driving, reconnection, paint synchronization and late join.
- [ ] Save on the host and restart the session. Compare ownership, vehicle count, paint and transforms on each peer.

## Build and distribution

- [ ] Run `just setup` twice, check override preservation and C# Dev Kit. Run `just clean`, `just build`, `just package` and `just verify`. Verify should reject stale packages without modifying them.
- [ ] Run `just verify-packages` without local props, game references or build outputs. Check tag mismatches, missing or duplicate release notes, runtime swaps, damaged archives and extra entries. Review both ZIPs for one matching DLL.
- [ ] Extract each archive on its own clean runtime. Check a second independently generated IL2CPP wrapper set for S1IC040, runtime validation and patch errors. Verify S1API, vehicle delivery, save and rev playback there.
- [ ] Lint both workflows and review mocked Git and GitHub checks. Only after a separately authorized release, verify the hosted tag checkout, draft, prerelease/latest flags, installation notes, published ZIP hashes, and safe rejection of duplicate publication.
