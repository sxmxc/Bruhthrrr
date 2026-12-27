using Bruhthrrr.Utils;
using ScheduleOne.PlayerScripts;
using ScheduleOne.Vehicles;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class Riding
{
    private static readonly List<Riding> active = new();
    private readonly LandVehicle bike;
    private readonly Transform model, pivot, front, rear;
    private readonly MotorcycleAudio audio;
    private Player? rider;
    private Handlebars? hands;
    private bool previousVisibility;
    private float lean, spin;
    private float steering = 1f, gearing = 1f, nextTuningRead;

    private Riding(LandVehicle vehicle)
    {
        bike = vehicle;
        audio = new MotorcycleAudio(vehicle);
        model = Motorcycle.Part(bike.transform, Constants.Model);
        pivot = Motorcycle.Part(model, "Pivot");
        front = Motorcycle.Part(model, "Wheel_Front");
        rear = Motorcycle.Part(model, "Wheel_Rear");
        Core.Log($"Chopper started at {bike.transform.position}, owned={bike.IsPlayerOwned}, host={bike.IsServer}");
    }

    internal static void Add(LandVehicle bike) => active.Add(new Riding(bike));

    internal static void Remove(LandVehicle bike)
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i].bike != bike) continue;
            var entry = active[i];
            active.RemoveAt(i);
            entry.Stop();
        }
    }

    internal static void Reset()
    {
        foreach (var entry in active.ToArray()) Core.Guard("Dismount on unload", entry.Stop);
        active.Clear();
    }

    internal static void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var entry = active[i];
            try
            {
                if (entry.bike) { entry.Animate(); continue; }
            }
            catch (Exception ex) { Core.Warn("Chopper animation", ex); }
            active.RemoveAt(i);
            Core.Guard("Interrupted ride", entry.Stop);
        }
    }

    private void Stop()
    {
        audio.Stop();
        if (bike && bike.LocalPlayerIsInVehicle && Player.Local)
            Core.Guard("Native dismount", bike.ExitVehicle);
        Dismount();
    }

    private void Dismount()
    {
        hands = null;
        if (rider != null)
        {
            rider.Avatar.SetAnimationBool(Constants.Pose, false);
            if (rider == Player.Local) rider.SetThirdPersonMeshesVisibility(previousVisibility);
            Core.Log("Dismounted Chopper and restored rider visibility.");
        }
        rider = null;
    }

    private void Animate()
    {
        audio.Update(bike);
        var driver = bike.DriverPlayer;
        if (driver && driver.CurrentVehicle != bike.NetworkObject) driver = null;
        if (rider != driver)
        {
            Dismount();
            nextTuningRead = 0f;
            rider = driver;
            if (rider != null)
            {
                previousVisibility = rider.ThirdPersonMeshesVisibleToLocalPlayer;
                if (rider == Player.Local)
                {
                    rider.SetThirdPersonMeshesVisibility(true);
                    rider.SetVisible(true, true);
                }
                else rider.SetVisible(true);
                rider.Avatar.SetAnimationBool(Constants.Pose, true);
                Core.Guard("Chopper hand placement", () => hands = new Handlebars(rider.Avatar));
                Core.Log($"Mounted Chopper, local driver={bike.LocalPlayerIsDriver}, hand tracking={hands != null}.");
            }
        }

        float speed = bike.Speed_Kmh;
        if (!rider && Mathf.Abs(speed) < .1f && Mathf.Abs(lean) < .01f) return;
        float turn = bike.CurrentSteerAngle;
        // Read on mount and catch delayed co-op updates without reflection every frame.
        if (Tuning.Enabled && Time.unscaledTime >= nextTuningRead)
        {
            Tuning.Read(bike, out steering, out gearing);
            nextTuningRead = Time.unscaledTime + .5f;
        }
        float fraction = Mathf.Clamp01(Mathf.Abs(speed) / (Constants.TopSpeed * gearing));
        if (bike.LocalPlayerIsDriver)
        {
            float angle = Mathf.SmoothStep(Constants.Steering, 14f, fraction);
            bike.maxSteeringAngle = Mathf.Min(Constants.Steering, angle * steering);
        }
        float target = -Mathf.Clamp(turn / 18f, -1f, 1f) * Constants.MaxLean * fraction;
        lean = Mathf.MoveTowards(lean, target, Time.deltaTime * 55f);
        model.localRotation = Quaternion.Euler(0, 180, lean);
        // Keep the far grip within reach at full steering lock.
        pivot.localRotation = Quaternion.Euler(0, turn * .65f, 0);
        spin = (spin + speed / 3.6f / .35f * Mathf.Rad2Deg * Time.deltaTime) % 360f;
        front.localRotation = rear.localRotation = Quaternion.Euler(spin, 0, 0);
        if (rider != null)
        {
            var seat = bike.Seats[0].transform;
            var avatar = rider.Avatar.transform;
            avatar.rotation = seat.rotation;
            avatar.position = seat.position - seat.up * (.825f * avatar.localScale.y);
            try { hands?.Align(pivot, seat); }
            catch (Exception ex)
            {
                hands = null;
                Core.Warn("Chopper grip tracking", ex);
            }
        }
    }
}
