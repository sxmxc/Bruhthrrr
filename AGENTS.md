# Bruhthrrr

- Read both repository skills in `.agents/skills` before gameplay changes. Apply `schedule-one-modding` to reference, wrapper, prefab and lifecycle checks. Use `schedule-one-custom-npcs` for the existing Jeremy and biker interactions. Keep their native identity, dialogue and schedules.
- Target Schedule I 0.4.9, stable S1API.Forked 3.3.0 and the pinned S1Interop compiler. Keep shared Mono-style C# and the generated DualRuntime architecture. Validate IL2CPP first, then Mono.
- Keep matching independent Mono references and loader roots in ignored `local.build.props`. Preserve overrides and leave deployment disabled. Never commit game files, generated references, source dumps, logs, exports, audio or private configuration.
- Reuse game-owned meshes, materials and clips through native references. Change only the independent S1API clone. Keep the vehicle code stable, preserve FishNet registration order, native authority and save ownership, and guard the dealership against failed delivery.
- Use `just setup`, `just build` or `dotnet build Bruhthrrr.csproj -c DualRuntime`. Run `just package` explicitly, then `just verify`. Use `just ci` for artifact-only validation. Keep the [manual checks](docs/testing.md) separate.
- Reassess the narrow [S1Interop issue #5](https://github.com/ifBars/S1Interop/issues/5) exclusion if any native event subscription or tool version changes. Keep runtime validation enabled.
- Maintain VERSION with `just bump`, add one matching dated CHANGELOG.md section, and track only two mod DLLs plus the corresponding one-DLL ZIPs in packages. Verification must never refresh them.
- `just release` pushes the current branch and annotated tag. The GitHub Release workflow validates and publishes both ZIPs from that revision. Use only simulated commands or isolated fixtures in tests. No commit, tag, push, deployment or publication without explicit authorization.
