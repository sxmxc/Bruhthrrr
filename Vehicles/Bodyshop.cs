using System;
using System.Collections.Generic;
using System.Reflection;
using Bruhthrrr.Utils;
using ScheduleOne.Vehicles;

namespace Bruhthrrr;

// Use Marco's public category API without loading the optional mod on Mono.
internal static class Bodyshop
{
    internal static void Register(Assembly shop, bool xenon)
    {
        var api = shop.GetType("MarcosBodyshop.Api.BodyshopApi", true)!;
        var method = api.GetMethod("Gate", new[] { typeof(string), typeof(Func<LandVehicle, string>) })
            ?? throw new MissingMethodException(api.FullName, "Gate");
        var gate = (Action<string, Func<LandVehicle, string?>>)method.CreateDelegate(
            typeof(Action<string, Func<LandVehicle, string>>));
        // Suspension also lowers the car.
        foreach (var id in new[] { "stance", "hydraulics", "suspension", "trunk", "booster" })
            gate(id, HideOnChopper);

        var entry = api.Assembly.GetType("MarcosBodyshop.Api.BodyshopEntry", true)!;
        typeof(Bodyshop).GetMethod(nameof(RegisterEntries), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(entry).Invoke(null, new object[] { api, xenon, gate });
    }

    // An empty result hides the category. Null leaves other vehicles alone.
    private static string? HideOnChopper(LandVehicle vehicle) =>
        vehicle && vehicle.VehicleCode == Constants.Code ? "" : null;

    private static void RegisterEntries<T>(Type api, bool xenon,
        Action<string, Func<LandVehicle, string?>> gate) where T : class, new()
    {
        var category = api.Assembly.GetType("MarcosBodyshop.Api.BodyshopCategory", true)!;
        var register = api.GetMethod("RegisterCategory", new[] { category })
            ?? throw new MissingMethodException(api.FullName, "RegisterCategory");
        Core.Guard("Biker Finishes menu", () => register.Invoke(null, new[] { Finishes<T>(category) }));
        Core.Guard("Chopper Lighting menu", () =>
        {
            var get = api.GetMethod("Category", new[] { typeof(string) })
                ?? throw new MissingMethodException(api.FullName, "Category");
            var looks = get.Invoke(null, new object[] { "looks" })
                ?? throw new InvalidOperationException("Marco's Lights & Looks category is unavailable.");
            register.Invoke(null, new[] { Lighting<T>(looks, xenon) });
            if (get.Invoke(null, new object[] { LightingId }) == null)
                throw new InvalidOperationException("Marco's did not register Chopper Lighting.");
            gate("looks", HideOnChopper);
        });
    }

    private static object Finishes<T>(Type category) where T : class, new()
    {
        var finishes = Activator.CreateInstance(category)!;
        static void Set(object target, string key, object value)
        {
            var type = target.GetType();
            var field = type.GetField(key) ?? throw new MissingFieldException(type.FullName, key);
            field.SetValue(target, value);
        }

        static bool Applies(LandVehicle v) => v && v.VehicleCode == Constants.Code && v.IsPlayerOwned;
        static void Cancel(LandVehicle v) => Core.Guard("Cancel finish preview", () => BikerFinish.For(v)?.Preview(null));
        var choices = new List<T>();
        foreach (var (variant, label) in BikerFinish.Options)
        {
            var entry = new T();
            Set(entry, "Id", "bruhthrrr_finish_" + variant);
            Set(entry, "Label", label);
            Set(entry, "Price", 0);
            Set(entry, "Installed", (Func<LandVehicle, bool>)(v => BikerFinish.For(v)?.Installed == variant));
            Set(entry, "Preview", (Action<LandVehicle>)(v =>
                Core.Guard("Marco finish preview", () => BikerFinish.For(v)?.Preview(variant))));
            Set(entry, "EndPreview", (Action<LandVehicle>)Cancel);
            Set(entry, "Apply", (Func<LandVehicle, string?>)(v =>
            {
                try
                {
                    if (BikerFinish.For(v) is { } paint) return paint.Apply(variant);
                }
                catch (Exception ex) { Core.Warn("Marco finish installation", ex); }
                return "Chopper finish unavailable.";
            }));
            choices.Add(entry);
        }

        IEnumerable<T> Entries(LandVehicle v)
        {
            if (!Applies(v)) yield break;
            for (int i = 0; i < choices.Count; i++)
                if (BikerFinish.Available(BikerFinish.Options[i].Variant)) yield return choices[i];
        }

        Set(finishes, "Id", "bruhthrrr_finishes");
        Set(finishes, "Label", "Biker Finishes");
        Set(finishes, "Icon", "wrench");
        Set(finishes, "Order", 110);
        Set(finishes, "AppliesTo", (Func<LandVehicle, bool>)Applies);
        Set(finishes, "Entries", (Func<LandVehicle, IEnumerable<T>>)Entries);
        Set(finishes, "Left", (Action<LandVehicle>)Cancel);
        return finishes;
    }

    private const string LightingId = "bruhthrrr_lighting";

    private static object Lighting<T>(object looks, bool xenon)
    {
        var category = looks.GetType();
        FieldInfo Field(string name) => category.GetField(name) ?? throw new MissingFieldException(category.FullName, name);
        var entries = (Func<LandVehicle, IEnumerable<T>>)Field("Entries").GetValue(looks)!;
        var id = typeof(T).GetField("Id") ?? throw new MissingFieldException(typeof(T).FullName, "Id");
        var applies = (Func<LandVehicle, bool>?)Field("AppliesTo").GetValue(looks);

        bool ForBike(LandVehicle v) => v && v.VehicleCode == Constants.Code && (applies == null || applies(v));
        IEnumerable<T> Lights(LandVehicle v)
        {
            if (!ForBike(v)) yield break;
            foreach (var entry in entries(v))
            {
                if (id.GetValue(entry) is not string key) continue;
                // Keep the original stock options, prices, camera, previews and host purchase callbacks.
                if (key.StartsWith("neon_", StringComparison.Ordinal) ||
                    key.StartsWith("neonsides_", StringComparison.Ordinal) ||
                    (xenon && key.StartsWith("xenon_", StringComparison.Ordinal)))
                    yield return entry;
            }
        }

        var lights = Activator.CreateInstance(category)!;
        foreach (var name in new[] { "Garage", "Order", "Icon", "Camera", "Locked", "Entered", "Left" })
        {
            var field = Field(name);
            field.SetValue(lights, field.GetValue(looks));
        }
        Field("Id").SetValue(lights, LightingId);
        Field("Label").SetValue(lights, "Lighting");
        Field("AppliesTo").SetValue(lights, (Func<LandVehicle, bool>)ForBike);
        Field("Entries").SetValue(lights, (Func<LandVehicle, IEnumerable<T>>)Lights);
        return lights;
    }
}
