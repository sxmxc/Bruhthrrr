using System;
using System.Collections.Generic;
using System.Reflection;
using Bruhthrrr.Utils;
using ScheduleOne.Vehicles;

namespace Bruhthrrr;

// Use Marco's public category API without loading the optional mod on Mono.
internal static class FinishMenu
{
    internal static void Register(Type api)
    {
        var entry = api.Assembly.GetType("MarcosBodyshop.Api.BodyshopEntry", true)!;
        typeof(FinishMenu).GetMethod(nameof(RegisterEntries), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(entry).Invoke(null, new object[] { api });
    }

    private static void RegisterEntries<T>(Type api) where T : class, new()
    {
        var category = api.Assembly.GetType("MarcosBodyshop.Api.BodyshopCategory", true)!;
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
        var register = api.GetMethod("RegisterCategory", new[] { category })
            ?? throw new MissingMethodException(api.FullName, "RegisterCategory");
        register.Invoke(null, new[] { finishes });
        Core.Log("Marco's Biker Finishes registered.");
    }
}
