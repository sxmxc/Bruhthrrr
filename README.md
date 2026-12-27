# Bruhthrrr

Buy the bikers’ Chopper from **Jeremy at Hyland Auto** for **$7,500**. It seats one, has no trunk and uses the usual vehicle controls. You can repaint the tank and rear mudguard at the paint shop.

**Back up your save first.** If you remove the mod and save again, the game can drop your bike from the save. To uninstall safely, restore a save from before you bought it.

## Install

Bruhthrrr targets **Schedule I 0.4.9f5**. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (built with 0.7.5) and [S1API.Forked 3.3.0](https://github.com/ifBars/S1API/releases/tag/v3.3.0). Extract the whole S1API archive beside `Schedule I.exe`, including `Plugins` and `UserLibs`.

Choose one ZIP from [packages](packages/) and extract it beside `Schedule I.exe`. If you’re updating, remove the old Bruhthrrr DLL from `Mods` first.

| Steam branch | ZIP ending |
| --- | --- |
| Default | `-Il2cpp.zip` |
| Alternate | `-Mono.zip` |

## At the dealership

Ask Jeremy to buy a vehicle. **Chopper ($7,500)** should be between Shitbox and Veeper. Jeremy checks your online balance even if you plan to pay cash. If the delivery area is full, move a vehicle out of the way.

In co-op, only the host can buy a bike. Everyone needs the same mods in the same load order. Co-op is still experimental.

## Optional tuning on IL2CPP

The Chopper runs with its usual requirements. For tuning, this beta targets [Chassis 1.16.0](https://github.com/DooDesch-Mods/ScheduleOne-Chassis/releases/tag/v1.16.0) and [Marco’s Bodyshop 1.5.0](https://github.com/DooDesch-Mods/ScheduleOne-MarcosBodyshop/releases/tag/v1.5.0). Follow each mod’s installation instructions for its dependencies. Chassis alone supplies the tuning system. Marco adds the garage menu.

At Marco’s, choose **Lighting** to preview xenon headlights, underglow colours and placement. The Chopper uses this menu in place of Lights & Looks. Rim colour, window tint, tyre smoke, ride height, hydraulics, suspension, trunk and nitro stay hidden. You can still tune the engine, brakes, transmission, turbo, steering, weight, grip or drift tires, paint and horn.

Chassis saves the lighting with the vehicle. On Chassis 1.16.0, Bruhthrrr can colour the beam itself if the game’s old headlight getter is missing. Newer Chassis versions handle the beam themselves.

The headlamp lens follows the headlight switch with or without Chassis. This beta still needs in-game testing. Use a copy of your save and follow the [three-stage test](docs/testing.md#optional-tuning-on-il2cpp).

## Troubleshooting

Search `MelonLoader/Latest.log` for `[Bruhthrrr]`. You should see registration at launch, the listing after the save loads, and messages when you mount and first hit the gas. For steering, lean and rev diagnostics, set `DebugLogs = true` under `[Bruhthrrr]` in `UserData/MelonPreferences.cfg` and restart.

If you report a problem, include those lines, your Steam branch and whether you were playing solo, hosting or joining.

## Building from source

[Set up the game references](docs/implementation-notes.md#building-on-windows), then run `just setup` and `just build`. Use `just package` to update both downloads and `just verify` to compare them with a fresh build. Neither installs the mod.

[How the bike works](docs/implementation-notes.md) · [In-game checks](docs/testing.md) · [Changelog](CHANGELOG.md)
