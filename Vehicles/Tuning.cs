using System;
using System.Reflection;
using Bruhthrrr.Utils;
using ScheduleOne.Vehicles;

namespace Bruhthrrr;

// Bind only registered mods. Neither optional assembly is a build or loader dependency.
internal static class Tuning
{
    private static Func<LandVehicle, object>? statsOf;
    private static FieldInfo steer = null!, gearing = null!;
    internal static bool Enabled => statsOf != null;

    internal static void Initialize(Assembly? chassis, Assembly? shop, bool xenon = false)
    {
        if (chassis == null)
        {
            Core.Log("Chassis absent. Using stock Chopper handling.");
            return;
        }

        Core.Guard("Chassis tuning", () =>
        {
            var api = chassis.GetType("Chassis.Api.ChassisApi", true)!;
            var method = api.GetMethod("TuningStatsOf", new[] { typeof(LandVehicle) })
                ?? throw new MissingMethodException(api.FullName, "TuningStatsOf");
            FieldInfo Factor(string name)
            {
                var field = method.ReturnType.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                if (field?.FieldType != typeof(float)) throw new MissingFieldException(method.ReturnType.FullName, name);
                return field;
            }
            steer = Factor("Steer");
            gearing = Factor("Gearing");
            statsOf = (Func<LandVehicle, object>)method.CreateDelegate(typeof(Func<LandVehicle, object>));
            Core.Log("Chassis steering and gearing enabled.");
        });

        if (shop == null) return;
        Core.Guard("Marco's Bodyshop categories", () =>
        {
            var api = shop.GetType("MarcosBodyshop.Api.BodyshopApi", true)!;
            var method = api.GetMethod("Gate", new[] { typeof(string), typeof(Func<LandVehicle, string>) })
                ?? throw new MissingMethodException(api.FullName, "Gate");
            var gate = (Action<string, Func<LandVehicle, string?>>)method.CreateDelegate(
                typeof(Action<string, Func<LandVehicle, string>>));
            // Suspension also lowers the car. Looks bundles rim paint and window tint.
            foreach (var id in new[] { "stance", "hydraulics", "suspension", "trunk", "looks", "booster" })
                gate(id, HideOnChopper);
            if (!Enabled) gate("steering", HideOnChopper);
            Core.Log("Marco's Bodyshop Chopper restrictions enabled.");
            Core.Guard("Biker Finishes menu", () => FinishMenu.Register(api));
            Core.Guard("Chopper Lighting menu", () => LightingMenu.Register(api, xenon));
        });
    }

    // An empty result hides the category. Null leaves every other vehicle's rules alone.
    private static string? HideOnChopper(LandVehicle vehicle) =>
        vehicle && vehicle.VehicleCode == Constants.Code ? "" : null;

    internal static void Read(LandVehicle bike, out float turn, out float ratio)
    {
        turn = ratio = 1f;
        if (statsOf == null) return;
        try
        {
            var stats = statsOf(bike);
            float s = (float)steer.GetValue(stats)!;
            float g = (float)gearing.GetValue(stats)!;
            if (s > 0 && !float.IsInfinity(s)) turn = s;
            if (g > 0 && !float.IsInfinity(g)) ratio = g;
        }
        catch (Exception ex)
        {
            Core.Warn("Chassis stats unavailable, using stock steering and gearing", ex);
        }
    }
}
