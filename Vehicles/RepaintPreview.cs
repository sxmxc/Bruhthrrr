using Bruhthrrr.Utils;
using ScheduleOne.DevUtilities;
using ScheduleOne.PlayerScripts;
using ScheduleOne.UI;
using UnityEngine;

namespace Bruhthrrr;

internal static class RepaintPreview
{
    internal static VehicleModMenu? Pending;

    internal static void Frame()
    {
        // Open aligns the rear of the vehicle and sets a 60-degree camera after a fade.
        // Wait for that frame, then let the menu's normal close restore the player's view.
        var menu = Pending;
        Pending = null;
        if (menu == null || !menu.currentVehicle || menu.currentVehicle.VehicleCode != Constants.Code) return;
        if (!menu.IsOpen)
        {
            Pending = menu;
            return;
        }

        var camera = PlayerSingleton<PlayerCamera>.Instance;
        var position = menu.CameraPosition.position;
        var center = menu.currentVehicle.transform.position;
        camera.OverrideTransform(position, Quaternion.LookRotation(center - position, Vector3.up), 0f);
        camera.OverrideFOV(38f, 0f);
        Core.Guard("Chopper finish panel", () => FinishPanel.Open(menu));
        Core.Trace("Centered repaint preview on the Chopper.");
    }
}
