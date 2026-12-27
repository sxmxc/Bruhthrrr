using HarmonyLib;
using ScheduleOne.Dialogue;
using ScheduleOne.Vehicles;

namespace Bruhthrrr;

internal static class Patches
{
    internal static bool Ready { get; private set; }

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        void Hook(Type owner, string name, string handler, bool before)
        {
            var target = AccessTools.Method(owner, name) ?? throw new MissingMethodException(owner.FullName, name);
            var patch = new HarmonyMethod(typeof(Patches), handler);
            harmony.Patch(target, prefix: before ? patch : null, postfix: before ? null : patch);
        }
        Hook(typeof(LandVehicle), "Start", nameof(Started), false);
        Hook(typeof(LandVehicle), "OnDestroy", nameof(Destroying), true);
        Hook(typeof(DialogueHandler_VehicleSalesman), "ChoiceCallback", nameof(Choice), true);
        Hook(typeof(DialogueHandler_VehicleSalesman), "CheckChoice", nameof(Check), false);
        Ready = true;
    }

    private static void Started(LandVehicle __instance)
    {
        if (__instance.VehicleCode == Utils.Constants.Code)
            Core.Guard("Motorcycle presentation", () => Riding.Add(__instance));
    }

    private static void Destroying(LandVehicle __instance)
    {
        if (__instance.VehicleCode == Utils.Constants.Code)
            Core.Guard("Motorcycle teardown", () => Riding.Remove(__instance));
    }

    private static bool Choice(DialogueHandler_VehicleSalesman __instance, string __0) =>
        Sales.Choose(__instance, __0);

    private static void Check(DialogueHandler_VehicleSalesman __instance, string __0, ref string __1, ref bool __result)
    {
        if (__result && Sales.Blocked(__instance, __0))
        {
            __result = false;
            __1 = "Clear a delivery space at Hyland Auto.";
        }
    }
}
