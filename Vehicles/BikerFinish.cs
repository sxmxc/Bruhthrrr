using Constants = Bruhthrrr.Utils.Constants;
using ScheduleOne.DevUtilities;
using ScheduleOne.Networking;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Modification;
using Steamworks;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class BikerFinish
{
    internal static readonly (int Variant, string Label)[] Options =
        { (0, "Standard paint"), (2, "Rally Blue"), (4, "Charcoal"), (5, "Ember") };
    private static readonly Dictionary<int, Material> paints = new();

    internal static void Prepare()
    {
        paints.Clear();
        foreach (var (variant, _) in Options)
        {
            if (variant == 0) continue;
            Core.Guard($"Biker finish V{variant}", () =>
            {
                var source = Motorcycle.FindSource($"Motorbike_Chopper_V{variant}");
                var tank = Motorcycle.Part(source.transform, "Chopper_Tank01");
                var paint = tank.GetComponent<MeshRenderer>().sharedMaterial;
                if (!paint || paint.name != $"Chopper_Paint0{variant}" || !paint.GetTexture("_BaseMap"))
                    throw new InvalidOperationException("Native Chopper paint unavailable.");
                paints.Add(variant, paint);
            });
        }
        Core.Log($"Found {paints.Count} textured Chopper finishes.");
    }

    internal static bool Available(int variant) => variant == 0 ||
        (paints.TryGetValue(variant, out var material) && material);

    private readonly LandVehicle bike;
    private EVehicleColor ownedColor;
    private readonly List<(MeshRenderer Renderer, int Index, MaterialPropertyBlock Original)> slots = new();
    private readonly MaterialPropertyBlock overlay = new();
    private int displayed, remote;
    private int? preview;
    private float nextRefresh;
    private string? guid;
    private string? lobbyKey;
    private int networkId = -1;

    internal BikerFinish(LandVehicle bike)
    {
        this.bike = bike;
        ownedColor = bike.OwnedColor;
        foreach (var part in bike.Color.BodyMeshes)
            slots.Add((part.Renderer, part.MaterialIndex, new MaterialPropertyBlock()));
    }

    internal static BikerFinish? For(LandVehicle bike) =>
        bike && bike.VehicleCode == Constants.Code ? Riding.FinishOf(bike) : null;

    internal int Installed => bike.IsServer ? FinishSave.Get(guid ??= bike.GUID.ToString()) : remote;

    internal void Preview(int? variant)
    {
        preview = variant;
        Show(variant ?? Installed);
    }

    internal string? Apply(int variant)
    {
        if (!bike || !bike.IsServer || !bike.IsSpawned || !bike.IsPlayerOwned || !Available(variant))
            return "Finish unavailable for this bike.";
        string id = bike.GUID.ToString();
        if (!Guid.TryParse(id, out var parsed) || parsed == Guid.Empty) return "Bike is still loading.";
        Show(variant);
        FinishSave.Set(id, variant);
        ownedColor = bike.OwnedColor;
        guid = id;
        preview = null;
        nextRefresh = 0;
        return null;
    }

    internal void Update()
    {
        if (!bike.IsSpawned) return;
        // Paid swatches change OwnedColor on the host, even when a client bought
        // the paint. A preview changes only the material.
        if (bike.IsServer && bike.IsPlayerOwned && bike.OwnedColor != ownedColor && Apply(0) == null)
            FinishPanel.PaintBought(this);
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + .5f;
        if (bike.IsServer) guid = bike.GUID.ToString();
        try { SyncLobby(); }
        catch (Exception ex) { Core.Warn("Biker finish lobby sync", ex); }
        Show(preview ?? Installed);
    }

    // Save by persistent GUID, but share by the current FishNet object ID. Lobby
    // metadata also reaches late joiners. No client writes and no prefab changes.
    private void SyncLobby()
    {
        if (!PersistentSingleton<Lobby>.InstanceExists) return;
        var lobby = PersistentSingleton<Lobby>.Instance;
        if (!lobby.IsInLobby || lobby.LobbyID == 0 || !SteamManager.Initialized) return;
        var id = new CSteamID(lobby.LobbyID);
        int objectId = bike.NetworkObject.ObjectId;
        if (objectId < 0) return;
        if (networkId != objectId)
        {
            networkId = objectId;
            lobbyKey = "bruhthrrr_finish_" + objectId;
        }
        string key = lobbyKey!;
        string value = SteamMatchmaking.GetLobbyData(id, key);
        if (bike.IsServer)
        {
            string selected = Installed.ToString();
            if (lobby.IsHost && value != selected && !(string.IsNullOrEmpty(value) && selected == "0"))
                SteamMatchmaking.SetLobbyData(id, key, selected);
        }
        else remote = value switch { "2" => 2, "4" => 4, "5" => 5, _ => 0 };
    }

    private void Show(int variant)
    {
        if (!Available(variant)) variant = 0;
        if (variant == displayed) return;
        foreach (var (renderer, index, original) in slots)
        {
            if (!renderer) continue;
            if (variant == 0)
            {
                renderer.SetPropertyBlock(original.isEmpty ? null : original, index);
                continue;
            }
            if (displayed == 0) renderer.GetPropertyBlock(original, index);
            var paint = paints[variant];
            renderer.GetPropertyBlock(overlay, index);
            overlay.SetTexture("_BaseMap", paint.GetTexture("_BaseMap"));
            overlay.SetColor("_BaseColor", Color.white);
            overlay.SetFloat("_Metallic", paint.GetFloat("_Metallic"));
            overlay.SetFloat("_Smoothness", paint.GetFloat("_Smoothness"));
            renderer.SetPropertyBlock(overlay, index);
        }
        displayed = variant;
    }

    internal void Restore() => Show(0);
}
