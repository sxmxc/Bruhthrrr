# Bruhthrrr

![Bruhthrrr motorcycle banner](media/bruhthrrr-nexus-banner.png)

Jeremy sells the bikers’ **Chopper** for **$7,500** at Hyland Auto in Schedule I. It seats one, has no trunk and gives a short rev every time you hit the gas.

**1.2.0** adds three free biker finishes, motorcycle engine sounds from idle to cruising speed and a Cheetah chassis. The bike and rider lean together as you steer, even while coasting. The hidden road wheels can still catch kerbs outside the visible tyres.

## Install

**Back up your save before buying a Chopper.** Keep Bruhthrrr installed while you own one. Saving without it can remove the bike from your save. To uninstall safely, restore a save from before you bought it.

1. For **Schedule I 0.4.9f5**, install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (0.7.5) and [S1API.Forked 3.3.0](https://github.com/ifBars/S1API/releases/tag/v3.3.0). Extract the entire S1API archive beside `Schedule I.exe`, including `Plugins` and `UserLibs`.
2. If you’re updating, remove the old Bruhthrrr DLL from `Mods`, including any alpha or beta build.
3. Pick **one** ZIP for your Steam branch and extract it beside `Schedule I.exe`.

| Steam branch | Download |
| --- | --- |
| Default (IL2CPP) | [Bruhthrrr-1.2.0-Il2cpp.zip](packages/Bruhthrrr-1.2.0-Il2cpp.zip) |
| Alternate (Mono) | [Bruhthrrr-1.2.0-Mono.zip](packages/Bruhthrrr-1.2.0-Mono.zip) |

## Buy and ride

Ask Jeremy to buy a vehicle. Look for **Chopper** between Shitbox and Veeper. Jeremy checks your online balance even if you plan to pay cash. If the lot is full, clear a delivery space first.

Use the usual driving controls. Hold **A** or **D** to lean 34° in either direction, even while stopped. Release to straighten. A controller stick allows partial lean. Press **H** to toggle the headlight. The regular paint shop can repaint the tank and rear mudguard.

**Co-op is experimental.** Only the host can buy a Chopper. Everyone needs the same mods in the same load order.

<p align="center">
  <img src="media/hyland-auto-chopper-listing.png" width="40%" alt="Jeremy’s vehicle list with the $7,500 Chopper selected">
  <img src="media/chopper-rider-at-gas-mart-in-rain.png" width="57%" alt="Rider on a Chopper outside Gas Mart in the rain">
</p>

### Biker finishes

At the regular paint shop, use **Biker Finishes** to preview **Rally Blue**, **Charcoal** or **Ember**. Select **Apply finish** to keep it for free, or leave to cancel. **Standard paint** reveals your saved colour. Buying a regular paint swatch replaces the finish and costs the usual repaint fee.

Each Chopper remembers its own finish. In Steam co-op, the host gets the regular shop panel. With Marco’s Bodyshop on IL2CPP, other players can also choose **Biker Finishes** through Marco’s menu. Switch back to **Standard paint** before trying Marco’s base paint colours.

| Ember preview at the paint shop | Charcoal installed at Marco’s |
| --- | --- |
| ![Chopper with the Ember finish selected for preview](media/chopper-repaint-ember-preview.png) | ![Marco’s Biker Finishes menu showing Charcoal installed](media/marcos-bodyshop-chopper-charcoal-installed.png) |

## Optional tuning on IL2CPP

You can buy, ride and repaint the Chopper without either tuning mod. For the garage menu, install [Chassis 1.16.0](https://github.com/DooDesch-Mods/ScheduleOne-Chassis/releases/tag/v1.16.0) and [Marco’s Bodyshop 1.5.0](https://github.com/DooDesch-Mods/ScheduleOne-MarcosBodyshop/releases/tag/v1.5.0) with their dependencies.

- Open **Lighting** to preview xenon headlights and pick the colour and placement of the underglow. Choose **Stock** to undo an upgrade.
- Tune the engine, brakes, transmission, turbo, steering and weight. You can also change the paint and horn.
- **Tyres** offers grip and drift settings. The wheels keep their original look. Rim colour, window tint, tyre smoke, ride height, suspension, hydraulics, trunk and nitro are hidden on the Chopper.

| Engine Tune 3 | Orange underglow preview |
| --- | --- |
| ![Marco’s engine menu with Engine Tune 3 installed](media/marcos-bodyshop-chopper-engine-tune-3.png) | ![Orange neon under the Chopper at Marco’s](media/marcos-bodyshop-chopper-orange-underglow.png) |

**Removing the tuning mods?** Keep Bruhthrrr installed. Your saved Chopper stays rideable without Marco’s and Chassis. Chassis saves upgrades separately, so back up your save first if you want to keep your setup.

## Troubleshooting

If the bike is missing from Jeremy’s list, check that you’re hosting and have the right DLL for your branch. Search `MelonLoader/Latest.log` for `[Bruhthrrr]`. Look for `Registered Chopper` at startup and `Added Chopper` after loading the save.

For steering, lean and rev details, set `DebugLogs = true` under `[Bruhthrrr]` in `UserData/MelonPreferences.cfg` and restart. If you report a problem, include the relevant log lines, your Steam branch, any tuning mods and whether you were playing solo, hosting or joining.

[Build from source](docs/implementation-notes.md#building-on-windows) · [How the bike works](docs/implementation-notes.md#the-chopper-prefab) · [In-game checks](docs/testing.md) · [Changelog](CHANGELOG.md)
