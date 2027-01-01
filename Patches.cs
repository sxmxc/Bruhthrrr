using Bruhthrrr.Utils;
using HarmonyLib;
using ScheduleOne.Dialogue;
using ScheduleOne.Money;
using ScheduleOne.UI;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;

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
        Hook(typeof(VehicleSound), "EngineStart", nameof(StartEngine), true);
        Hook(typeof(LandVehicle), "Start", nameof(Started), false);
        Hook(typeof(LandVehicle), "OnDestroy", nameof(Destroying), true);
        Hook(typeof(DialogueHandler_VehicleSalesman), "ChoiceCallback", nameof(Choice), true);
        Hook(typeof(DialogueHandler_VehicleSalesman), "CheckChoice", nameof(Check), false);
        Hook(typeof(DialogueHandler_VehicleSalesman), "ModifyChoiceText", nameof(ModelName), false);
        Hook(typeof(DialogueHandler_VehicleSalesman), "ModifyDialogueText", nameof(Confirmation), true);
        Ready = true;
        Core.Guard("Repaint preview hook", () =>
        {
            Hook(typeof(VehicleModMenu), "Open", nameof(Repaint), false);
            Hook(typeof(VehicleModMenu), "ColorClicked", nameof(PaintSelected), false);
            Hook(typeof(VehicleModMenu), "ConfirmButtonClicked", nameof(PaintBought), false);
        });
    }

    // MotorcycleAudio owns the three engine sources. Leave impacts and the handbrake alone.
    private static bool StartEngine(VehicleSound __instance) =>
        __instance.Vehicle.VehicleCode != Constants.Code;

    private static void PaintSelected(VehicleModMenu __instance) =>
        Core.Guard("Preview base colour", () => FinishPanel.PaintSelected(__instance));

    private static void PaintBought(VehicleModMenu __instance) =>
        Core.Guard("Restore base colour", () => FinishPanel.PaintBought(__instance));

    private static void Repaint(VehicleModMenu __instance, LandVehicle __0) =>
        RepaintPreview.Pending = __0 && __0.VehicleCode == Constants.Code ? __instance : null;

    private static void Started(LandVehicle __instance)
    {
        if (__instance.VehicleCode == Constants.Code)
            Core.Guard("Motorcycle presentation", () => Riding.Add(__instance));
    }

    private static void Destroying(LandVehicle __instance)
    {
        if (__instance.VehicleCode == Constants.Code)
            Core.Guard("Motorcycle teardown", () => Riding.Remove(__instance));
    }

    private static bool Choice(DialogueHandler_VehicleSalesman __instance, string __0) =>
        Sales.Choose(__instance, __0);

    // Native dialogue can still use the donor's localized name on IL2CPP.
    private static void ModelName(string __0, ref string __result)
    {
        if (__0 != Constants.Code) return;
        Core.Trace($"Hyland Auto generated '{__result}' for {__0}.");
        __result = $"{Constants.Name} <color=#19BEF0>({MoneyManager.FormatAmount(Constants.Price)})</color>";
    }

    private static void Confirmation(DialogueHandler_VehicleSalesman __instance, string __0, ref string __1)
    {
        if (__0 == "CONFIRM" && __instance._selectedVehicle?.vehicleCode == Constants.Code)
            __1 = __1.Replace("{Vehicle}", Constants.Name);
    }

    private static void Check(DialogueHandler_VehicleSalesman __instance, string __0, ref string __1, ref bool __result)
    {
        if (__result && Sales.Blocked(__instance, __0))
        {
            __result = false;
            __1 = "Clear a delivery space at Hyland Auto.";
        }
    }
}
