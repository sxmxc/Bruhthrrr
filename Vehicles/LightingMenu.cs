using System;
using System.Collections.Generic;
using System.Reflection;
using Bruhthrrr.Utils;
using ScheduleOne.Vehicles;

namespace Bruhthrrr;

internal static class LightingMenu
{
    private const string Id = "bruhthrrr_lighting";

    internal static void Register(Type api, bool xenon)
    {
        // Marco owns these types. Close the adapter over the actual entry type at runtime.
        var entry = api.Assembly.GetType("MarcosBodyshop.Api.BodyshopEntry", true)!;
        typeof(LightingMenu).GetMethod(nameof(RegisterEntries), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(entry).Invoke(null, new object[] { api, xenon });
    }

    private static void RegisterEntries<T>(Type api, bool xenon) where T : class
    {
        var get = api.GetMethod("Category", new[] { typeof(string) })
            ?? throw new MissingMethodException(api.FullName, "Category");
        var looks = get.Invoke(null, new object[] { "looks" })
            ?? throw new InvalidOperationException("Marco's Lights & Looks category is unavailable.");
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
        foreach (var name in new[] { "Garage", "Order", "Icon", "Camera", "Locked" })
        {
            var field = Field(name);
            field.SetValue(lights, field.GetValue(looks));
        }
        Field("Id").SetValue(lights, Id);
        Field("Label").SetValue(lights, "Lighting");
        Field("AppliesTo").SetValue(lights, (Func<LandVehicle, bool>)ForBike);
        Field("Entries").SetValue(lights, (Func<LandVehicle, IEnumerable<T>>)Lights);
        var register = api.GetMethod("RegisterCategory", new[] { category })
            ?? throw new MissingMethodException(api.FullName, "RegisterCategory");
        register.Invoke(null, new[] { lights });
        Core.Log($"Chopper Lighting registered. Underglow enabled, xenon={xenon}.");
    }
}
