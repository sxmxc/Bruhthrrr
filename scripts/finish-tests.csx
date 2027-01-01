
namespace S1API.Saveables
{
    public sealed class SaveableField : Attribute { public SaveableField(string name) { } }
}

namespace S1API.Internal.Abstraction
{
    public abstract class Saveable { protected virtual void OnLoaded() { } }
}

namespace ScheduleOne.Vehicles
{
    public sealed class PaintSlots
    {
        public readonly (MeshRenderer Renderer, int MaterialIndex)[] BodyMeshes = { (new MeshRenderer(), 1) };
    }
}

namespace ScheduleOne.Networking
{
    public sealed class Lobby
    {
        public bool IsInLobby = true, IsHost = true;
        public ulong LobbyID = 123;
    }
}

namespace ScheduleOne.DevUtilities
{
    public static class PersistentSingleton<T> where T : new()
    {
        public static bool InstanceExists = true;
        public static readonly T Instance = new();
    }
}

public static class SteamManager { public static bool Initialized = true; }
namespace Steamworks
{
    public readonly record struct CSteamID(ulong Value);
    public static class SteamMatchmaking
    {
        public static readonly Dictionary<string, string> State = new();
        public static string GetLobbyData(CSteamID id, string key) => State.GetValueOrDefault(key, "");
        public static bool SetLobbyData(CSteamID id, string key, string value)
        {
            State[key] = value;
            return true;
        }
    }
}

namespace Bruhthrrr
{
    static class Riding
    {
        internal static readonly Dictionary<LandVehicle, BikerFinish> Bikes = new();
        internal static BikerFinish? FinishOf(LandVehicle bike) => Bikes.GetValueOrDefault(bike);
    }

    static class Motorcycle
    {
        internal static Transform FindSource(string name)
        {
            var tank = new Transform();
            tank.Lens.sharedMaterial.name = "Chopper_Paint0" + name.Last();
            return tank;
        }
        internal static Transform Part(Transform model, string name) => model;
    }

    static class FinishTests
    {
        internal static void Run(LandVehicle bike, LandVehicle car)
        {
            BikerFinish.Prepare();
            var menu = BodyshopApi.Finishes!;
            var finish = Riding.Bikes[bike] = new BikerFinish(bike);
            var options = menu.Entries(bike).ToArray();
            if (menu.AppliesTo!(car) || !menu.AppliesTo(bike) || menu.Entries(car).Any() ||
                options.Length != 4 || options.Any(x => x.Price != 0) || !options[0].Installed(bike))
                throw new Exception("Wrong finish menu");
            var part = bike.Color.BodyMeshes[0].Renderer;
            part.Block = new MaterialPropertyBlock { isEmpty = false, Intensity = 7 };
            options[1].Preview(bike);
            if (part.Block?.Map?.name != "Chopper_Paint02" || finish.Installed != 0)
                throw new Exception("Preview leaked into save or missed texture");
            options[1].EndPreview(bike);
            if (part.Block?.Map != null || part.Block?.Intensity != 7) throw new Exception("Original block lost");
            if (options[2].Apply(bike) != null || !options[2].Installed(bike) ||
                options[3].Apply(car) == null || finish.Apply(3) == null) throw new Exception("Invalid application");
            options[3].Preview(bike);
            menu.Left!(bike);
            if (part.Block?.Map?.name != "Chopper_Paint04") throw new Exception("Cancel lost fitted finish");
            finish.Update();
            var peer = new LandVehicle { VehicleCode = Constants.Code, IsServer = false };
            var remote = new BikerFinish(peer);
            remote.Update();
            if (remote.Installed != 4 || remote.Apply(5) == null) throw new Exception("Remote sync or authority");
            var other = new LandVehicle { VehicleCode = Constants.Code, ObjectId = 43 };
            if (new BikerFinish(other).Installed != 0) throw new Exception("Finish leaked to second bike");
            var save = new FinishSave();
            var field = typeof(FinishSave).GetField("finishes", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var saved = field.GetValue(save);
            FinishSave.Reset();
            if (finish.Installed != 0) throw new Exception("Finish leaked between saves");
            field.SetValue(save, saved);
            if (new BikerFinish(bike).Installed != 4) throw new Exception("Reload lost finish");
            if (options[0].Apply(bike) != null || finish.Installed != 0 || part.Block?.Map != null)
                throw new Exception("Standard paint not restored");
            Time.unscaledTime += 1;
            finish.Update();
            remote.Update();
            if (remote.Installed != 0) throw new Exception("Stale finish on peer");
        }
    }
}
