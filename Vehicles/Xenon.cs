using System;
using System.Reflection;
using Bruhthrrr.Utils;
using HarmonyLib;
using ScheduleOne.DevUtilities;
using ScheduleOne.Vehicles;

namespace Bruhthrrr;

// Chassis 1.16.0 tries to call a removed getter even on paint previews. Intercept only
// its managed xenon step for our own bike. Chassis still owns the tuning and networking.
internal static class Xenon
{
    internal static Func<LandVehicle, string, string?>? Shown { get; private set; }
    internal static bool NeedsBeam { get; private set; }
    private static FieldInfo vehicle = null!;

    internal static bool Initialize(Assembly chassis, string version, HarmonyLib.Harmony harmony)
    {
        var api = chassis.GetType("Chassis.Api.ChassisApi", true)!;
        var shown = api.GetMethod("ShownTuning", new[] { typeof(LandVehicle), typeof(string) })
            ?? throw new MissingMethodException(api.FullName, "ShownTuning");
        Shown = (Func<LandVehicle, string, string?>)shown.CreateDelegate(typeof(Func<LandVehicle, string, string>));

        if (version != "1.16.0" || typeof(OptimizedLight).GetProperty("_Light") != null)
        {
            Core.Log("Using Chassis native xenon.");
            return true;
        }

        var apply = chassis.GetType("Chassis.Tune.Apply", true)!;
        var car = chassis.GetType("Chassis.Tune.Apply+Car", true)!;
        vehicle = car.GetField("V", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new MissingFieldException(car.FullName, "V");
        var step = apply.GetMethod("Step", BindingFlags.NonPublic | BindingFlags.Static, null,
            new[] { car, typeof(string), typeof(Action) }, null);
        if (vehicle.FieldType != typeof(LandVehicle) || step == null || step.ReturnType != typeof(void))
            throw new MissingMethodException(apply.FullName, "Step");
        harmony.Patch(step, prefix: new HarmonyMethod(typeof(Xenon), nameof(BeforeStep)));
        Core.Log("Chassis 1.16.0 xenon compatibility check enabled.");
        return true;
    }

    private static bool BeforeStep(object __0, string __1, ref Action __2)
    {
        if (__1 != "xenon") return true;
        try
        {
            var v = (LandVehicle?)vehicle.GetValue(__0);
            if (v == null || v.VehicleCode != Constants.Code) return true;
        }
        catch (Exception ex)
        {
            Core.Warn("Chassis xenon vehicle lookup", ex);
            return true;
        }
        if (NeedsBeam) return false;
        // Run the real step first, including on a backported fix. Leave unrelated errors
        // with Chassis's normal exception handler.
        var original = __2;
        __2 = () =>
        {
            try { original(); }
            catch (MissingMethodException ex) when (ex.Message.Contains("OptimizedLight.get__Light()"))
            {
                NeedsBeam = true;
                Core.Log("Using Chopper xenon fallback for missing OptimizedLight.get__Light().");
            }
        };
        return true;
    }
}
