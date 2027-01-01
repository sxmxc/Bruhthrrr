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
    private static MelonLogger.Instance? logger;
    private static readonly HashSet<string> warnings = new();

    public override void OnInitializeMelon()
    {
        logger = LoggerInstance;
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
            Log($"Registered Chopper with S1API. DebugLogs={debug.Value}.");
        });
        Guard("Dealership and rider hooks", () => Patches.Install(HarmonyInstance));
        if (Patches.Ready) Log("Hyland Auto and rider hooks installed.");
    }

    public override void OnLateInitializeMelon()
    {
        if (!MelonUtils.IsGameIl2Cpp()) return;
        Guard("Optional vehicle tuning", () =>
        {
            var chassis = FindMelon("Chassis", "DooDesch");
            var shop = FindMelon("Marco's Bodyshop", "DooDesch");
            bool xenon = false;
            if (chassis != null)
                Guard("Chopper xenon", () => xenon = Xenon.Initialize(
                    chassis.GetType().Assembly, chassis.Info.Version, HarmonyInstance));
            Tuning.Initialize(chassis?.GetType().Assembly, shop?.GetType().Assembly, xenon);
        });
    }

    private static void Loaded() => Guard("Hyland Auto listing", Sales.Open);
    private static void Reset()
    {
        warnings.Clear();
        RepaintPreview.Pending = null;
        Guard("Finish panel cleanup", FinishPanel.Close);
        FinishSave.Reset();
        Guard("World cleanup", Sales.Reset);
        Guard("Rider cleanup", Riding.Reset);
    }

    public override void OnLateUpdate()
    {
        Riding.Update();
        if (FinishPanel.Active) Guard("Finish panel", FinishPanel.Frame);
        if (RepaintPreview.Pending != null) Guard("Repaint preview", RepaintPreview.Frame);
    }

    public override void OnDeinitializeMelon()
    {
        GameLifecycle.OnPreSceneChange -= Reset;
        GameLifecycle.OnPreLoad -= Reset;
        GameLifecycle.OnLoadComplete -= Loaded;
        Reset();
    }

    internal static void Log(string text) => logger?.Msg(text);

    internal static bool DebugEnabled => debug?.Value == true;

    internal static void Trace(string text)
    {
        if (DebugEnabled) Log(text);
    }

    internal static void Guard(string context, Action action)
    {
        try { action(); }
        catch (Exception ex) { Warn(context, ex); }
    }

    internal static void Warn(string context, Exception ex)
    {
        if (warnings.Add(context)) logger?.Warning($"{context}: {ex}");
    }
}
