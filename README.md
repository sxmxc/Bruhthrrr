# Bruhthrrr

Buy a **Chopper** from Jeremy Wilkinson at Hyland Auto for **$7,500**. The bike has one seat, no trunk and the normal driving, braking, lights and exit controls. The model and acceleration sound come from Schedule I’s biker motorcycles. Visiting bikers keep their own bikes.

**Experimental alpha.** Built against Schedule I 0.4.9f5 on both runtimes. Gameplay, audio and co-op have not been verified in Unity. Back up your save before trying it.

## Installation

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) for Schedule I. The development installation uses 0.7.5.
2. Extract [S1API.Forked 3.3.0](https://github.com/ifBars/S1API/releases/tag/v3.3.0) into the game directory with its `Mods`, `Plugins` and `UserLibs` folders. IL2CPP needs the supplied `UserLibs/S1Interop.Runtime.dll`.
3. Download **one** matching ZIP and extract it beside `Schedule I.exe`. Remove any earlier Bruhthrrr DLL first.

| Steam branch | Choose | Installed file |
| --- | --- | --- |
| Default (IL2CPP) | Il2cpp ZIP | `mods/Bruhthrrr_Il2cpp.dll` |
| Alternate (Mono) | Mono ZIP | `mods/Bruhthrrr_Mono.dll` |

Use Jeremy’s usual vehicle dialogue. Keep enough online balance to select the listing and leave space in the delivery area. Try the normal paint service for the tank and mudguard. The engine blends a short biker rev with the car’s continuous sounds.

Only the host can purchase in co-op. All peers need matching mods and registration order. Treat multiplayer saves as experimental. The bike uses normal owned-vehicle records. **Removing the mod and saving again can permanently remove a Chopper.** Restore a pre-purchase backup when uninstalling. See the [changelog](CHANGELOG.md) and [manual checks](docs/testing.md).

## Development

Use Windows, PowerShell 7, Git, [just](https://github.com/casey/just), the .NET 10 SDK and .NET 8 runtime. Open `Bruhthrrr.sln` with C# Dev Kit and select DualRuntime / Any CPU. IL2CPP is the primary test runtime.

- Keep matching Mono `Managed` references with their adjacent `globalgamemanagers` from your own installation. The active IL2CPP installation can supply both MelonLoader directories and generated wrappers.
- Copy [example.build.props](example.build.props) to ignored `local.build.props`. Set both loader roots to the game folder and point `MonoAssembliesPath` at the independent Managed directory. Keep deployment off. Alternatively use `./setup.ps1 -Il2CppPath "<game root>" -MonoManaged "<managed directory>"` for first setup.
- Run `just setup` to restore the manifest-pinned S1Interop 0.1.0 compiler and editor references. Existing overrides survive setup. Edit the shared Mono-style source. See [implementation notes](docs/implementation-notes.md) for native integration and compiler safeguards.

| Command | Purpose |
| --- | --- |
| `just`, `just version` | List commands or print VERSION |
| `just build` | Run `dotnet build .\Bruhthrrr.csproj -c DualRuntime` with deployment off |
| `just clean` | Clean build outputs and temporary staging while keeping distributions |
| `just bump minor alpha` | Start the next minor alpha. Major, minor and patch accept optional alpha or beta |
| `just bump alpha`, `just bump beta`, `just bump stable` | Advance the prerelease or promote it |
| `just package` | Rebuild and stage both DLLs and single-runtime ZIPs in packages |
| `just verify` | Rebuild and compare existing packages, run validation and tests |
| `just ci`, `just verify-packages` | Check existing artifacts and run tests without game files |
| `just release` | With explicit authorization, verify, annotate the current version and atomically push the branch and tag |

## Releases

`VERSION` controls assembly metadata, package names and the tag. Use `MAJOR.MINOR.PATCH` with optional `-alpha.N` or `-beta.N`. Add a unique dated `## [VERSION] - YYYY-MM-DD` section under Unreleased, newest first. Package, verify, review the four files and include the exact binaries and ZIPs in the release commit. Retire obsolete archives when changing versions.

The local release command requires a clean branch, one origin push URL and an unused tag. If an atomic push fails, check the local tag, remote branch and remote tag before retrying the exact push printed by the command. Never force or replace a tag.

[Release](.github/workflows/release.yml) validates a pushed `v*` tag against the checked-out version and verifies the packages without game assemblies. It uses the matching changelog section and installation guidance, checks both draft assets before publishing, and checks them again afterward. Alpha and beta are prereleases. Inspect an existing draft or published release before retrying. The workflow refuses to replace it.
