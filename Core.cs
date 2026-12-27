using Bruhthrrr.Utils;
using MelonLoader;
using S1API.Lifecycle;
using S1API.Vehicles;

[assembly: MelonInfo(typeof(Bruhthrrr.Core), Constants.ModName, Constants.ModVersion, Constants.ModAuthor)]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace Bruhthrrr;

public sealed class Core : MelonMod
{
    private static MelonPreferences_Entry<bool>? debug;
    private static readonly HashSet<string> warnings = new();

    public override void OnInitializeMelon()
    {
        debug = MelonPreferences.CreateCategory(Constants.ModName)
            .CreateEntry("DebugLogs", false, "Enable Debug Logs");
        GameLifecycle.OnPreSceneChange += Reset;
        GameLifecycle.OnPreLoad += Reset;
        GameLifecycle.OnLoadComplete += Loaded;
        Guard("Motorcycle registration", () =>
        {
            if (!VehicleRegistry.RegisterType(new VehicleTypeDefinition
            {
                Code = Constants.Code, BaseCode = Constants.Donor, Name = Constants.Name,
                Price = Constants.Price, TopSpeed = Constants.TopSpeed, OnBuild = Motorcycle.Build
            })) throw new InvalidOperationException("S1API rejected the Chopper type.");
            Trace("Registered Chopper through S1API. Only managed lifecycle events are subscribed.");
        });
        Guard("Dealership and rider hooks", () => Patches.Install(HarmonyInstance));
    }

    private static void Loaded() => Guard("Hyland Auto listing", Sales.Open);
    private static void Reset()
    {
        warnings.Clear();
        Guard("World cleanup", Sales.Reset);
        Guard("Rider cleanup", Riding.Reset);
    }

    public override void OnLateUpdate() => Riding.Update();

    public override void OnDeinitializeMelon()
    {
        GameLifecycle.OnPreSceneChange -= Reset;
        GameLifecycle.OnPreLoad -= Reset;
        GameLifecycle.OnLoadComplete -= Loaded;
        Reset();
    }

    internal static void Trace(string text)
    {
        if (debug?.Value == true) MelonLogger.Msg(text);
    }

    internal static void Guard(string context, Action action)
    {
        try { action(); }
        catch (Exception ex) { Warn(context, ex); }
    }

    internal static void Warn(string context, Exception ex)
    {
        if (warnings.Add(context)) MelonLogger.Warning($"{context}: {ex}");
    }
}
