using Bruhthrrr.Utils;
using ScheduleOne;
using ScheduleOne.PlayerScripts;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class Riding
{
    private static readonly List<Riding> active = new();
    private readonly LandVehicle bike;
    private readonly Transform model, pivot, front, rear;
    private readonly MotorcycleAudio audio;
    private readonly VehicleSound sound;
    private Headlamp? headlamp;
    private BikerFinish? finish;
    private Player? rider;
    private Handlebars? hands;
    private bool previousVisibility;
    private Cornering corner;
    private float spin, nextTrace;

    private Riding(LandVehicle vehicle)
    {
        bike = vehicle;
        Motorcycle.FitBody(bike.Rb, bike.vehicleModel);
        sound = bike.GetComponentInChildren<VehicleSound>(true);
        audio = new MotorcycleAudio(sound);
        Core.Guard("Chopper finish", () => finish = new BikerFinish(bike));
        model = Motorcycle.Part(bike.transform, Constants.Model);
        Core.Guard("Chopper headlamp", () => headlamp = new Headlamp(bike, model));
        pivot = Motorcycle.Part(model, "Pivot");
        front = Motorcycle.Part(model, "Wheel_Front");
        rear = Motorcycle.Part(model, "Wheel_Rear");
        Core.Log($"Chopper started at {bike.transform.position}, owned={bike.IsPlayerOwned}, host={bike.IsServer}");
    }

    internal static void Add(LandVehicle bike) => active.Add(new Riding(bike));

    internal static BikerFinish? FinishOf(LandVehicle bike)
    {
        foreach (var ride in active)
            if (ride.bike == bike) return ride.finish;
        return null;
    }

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
            if (!entry.bike)
            {
                active.RemoveAt(i);
                Core.Guard("Destroyed Chopper", entry.Stop);
                continue;
            }
            // A presentation error must never eject the driver or untrack a live bike.
            try { entry.Animate(); }
            catch (Exception ex) { Core.Warn("Chopper animation", ex); }
            try { entry.audio.Update(entry.bike); }
            catch (Exception ex) { Core.Warn("Motorcycle audio", ex); }
        }
    }

    private void Stop()
    {
        if (headlamp is { } lamp) Core.Guard("Headlamp reset", lamp.Restore);
        if (finish is { } paint) Core.Guard("Finish reset", paint.Restore);
        Core.Guard("Stop motorcycle audio", audio.Stop);
        if (bike && bike.LocalPlayerIsInVehicle && Player.Local)
            Core.Guard("Native dismount", bike.ExitVehicle);
        Dismount();
    }

    private void Dismount()
    {
        hands = null;
        corner = default;
        if (model) model.localRotation = Quaternion.identity;
        if (pivot) pivot.localRotation = Quaternion.identity;
        if (rider != null)
        {
            if (rider.Avatar) rider.Avatar.SetAnimationBool(Constants.Pose, false);
            if (rider == Player.Local) rider.SetThirdPersonMeshesVisibility(previousVisibility);
            Core.Log("Dismounted Chopper and restored rider visibility.");
        }
        rider = null;
    }

    private void Animate()
    {
        // A garage preview runs while the Chopper is parked with no driver.
        if (headlamp is { } lamp)
        {
            try { lamp.Update(); }
            catch (Exception ex)
            {
                Core.Warn("Headlamp preview", ex);
                Core.Guard("Headlamp reset", lamp.Restore);
                headlamp = null;
            }
        }
        if (finish is { } paint)
        {
            try { paint.Update(); }
            catch (Exception ex) { Core.Warn("Finish update", ex); finish = null; }
        }
        var driver = bike.DriverPlayer;
        if (driver && (!driver.Avatar || driver.CurrentVehicle != bike.NetworkObject)) driver = null;
        if (rider != driver)
        {
            Dismount();
            nextTrace = 0f;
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
        if (!rider && Mathf.Abs(speed) < .1f) return;
        float turn = bike.CurrentSteerAngle;
        bool local = bike.LocalPlayerIsDriver;
        float axis = 0f;
        if (local)
        {
            if (bike.State.IsAcceptingInput) axis = GameInput.MotionAxis.x;
        }
        else if (Mathf.Abs(turn) > 3f)
        {
            // Replication can leave up to three degrees after the driver releases the stick.
            float limit = bike.ActualMaxSteeringAngle;
            if (limit > 0f) axis = turn / limit;
        }
        bool digital = local && GameInput.GetCurrentInputDeviceIsKeyboardMouse();
        if (rider) corner.Update(axis, digital, Time.deltaTime);
        model.localRotation = Quaternion.Euler(0, 0, corner.Lean);
        pivot.localRotation = Quaternion.Euler(0, corner.Bars, 0);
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
        if (Core.DebugEnabled && local && Time.unscaledTime >= nextTrace)
        {
            nextTrace = Time.unscaledTime + .1f;
            TraceHandling(axis, turn);
        }
    }

    private void TraceHandling(float axis, float steer)
    {
        var velocity = bike.transform.InverseTransformDirection(bike.Rb.velocity) * 3.6f;
        float yaw = Vector3.Dot(bike.Rb.angularVelocity, bike.transform.up) * Mathf.Rad2Deg;
        float roll = Mathf.DeltaAngle(0f, bike.transform.eulerAngles.z);
        int grounded = 0;
        float frontSlip = 0f, rearSlip = 0f;
        foreach (var wheel in bike.Wheels)
        {
            if (wheel.IsWheelGrounded()) grounded++;
            if (wheel.IsSteerWheel) frontSlip = Mathf.Max(frontSlip, wheel.DriftIntensity);
            else rearSlip = Mathf.Max(rearSlip, wheel.DriftIntensity);
        }
        // VehicleSound records significant impacts even when the engine is off.
        bool impact = sound.lastCollisionTime > 0f && Time.time - sound.lastCollisionTime < .25f;
        Core.Trace($"Cornering speed={velocity.z:F1} side={velocity.x:F1} yaw={yaw:F1} roll={roll:F1} " +
            $"axis={axis:F2} throttle={bike.currentThrottle:F2} steer={steer:F1} lean={corner.Lean:F1} " +
            $"brake={bike.BrakesApplied} handbrake={bike.HandbrakeApplied} grounded={grounded} " +
            $"slipFront={frontSlip:F2} slipRear={rearSlip:F2} impact={impact}");
    }
}
