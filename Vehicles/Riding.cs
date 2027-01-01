using Bruhthrrr.Utils;
using ScheduleOne;
using ScheduleOne.PlayerScripts;
using ScheduleOne.Vehicles;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class Riding
{
    private static readonly List<Riding> active = new();
    private readonly LandVehicle bike;
    private readonly Transform model, pivot, front, rear;
    private readonly List<Transform> hubs = new(4);
    private readonly MotorcycleAudio audio;
    private Headlamp? headlamp;
    private BikerFinish? finish;
    private Player? rider;
    private Handlebars? hands;
    private bool previousVisibility;
    private readonly Cornering corner = new();
    private float spin, heading, nextTrace, roll;
    private float steering = 1f, gearing = 1f, nextTuningRead;

    private Riding(LandVehicle vehicle)
    {
        bike = vehicle;
        foreach (var wheel in bike.GetComponentsInChildren<Wheel>(true))
            if (wheel.wheelModel) hubs.Add(wheel.wheelModel);
        audio = new MotorcycleAudio(vehicle);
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
        if (headlamp is { } lamp) Core.Guard("Headlamp reset", lamp.Restore);
        if (finish is { } paint) Core.Guard("Finish reset", paint.Restore);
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
        audio.Update(bike);
        var driver = bike.DriverPlayer;
        if (driver && driver.CurrentVehicle != bike.NetworkObject) driver = null;
        if (rider != driver)
        {
            Dismount();
            nextTuningRead = nextTrace = 0f;
            heading = bike.transform.eulerAngles.y;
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
        if (!rider && Mathf.Abs(speed) < .1f && corner.Lean == 0f) return;
        float turn = bike.CurrentSteerAngle;
        // Read on mount and catch delayed co-op updates without reflection every frame.
        if (Tuning.Enabled && Time.unscaledTime >= nextTuningRead)
        {
            Tuning.Read(bike, out steering, out gearing);
            nextTuningRead = Time.unscaledTime + .5f;
        }
        float limit = Cornering.Lock(speed, steering, gearing);
        float input = rider ? Cornering.RemoteInput(turn, limit) : 0f;
        float roadSpeed = speed;
        if (bike.LocalPlayerIsDriver && rider != null)
        {
            bike.maxSteeringAngle = limit;
            input = Mathf.Clamp(turn / Mathf.Max(1f, limit), -1f, 1f);
            if (!bike.overrideControls && bike.State != null && bike.State.IsAcceptingInput &&
                !rider.IsTased && !rider.Seizure && !rider.Disoriented)
                input = Cornering.DriverInput(GameInput.MotionAxis.x, turn);
            if (speed > 0f)
                roadSpeed = Vector3.ProjectOnPlane(bike.Rb.velocity, Vector3.up).magnitude * 3.6f;
        }

        float dt = Time.deltaTime;
        float current = bike.transform.eulerAngles.y;
        float yaw = dt > 0f ? Mathf.DeltaAngle(heading, current) / dt : 0f;
        heading = current;
        corner.Step(dt, roadSpeed, input, yaw);
        // Smooth suspension changes over kerbs without changing the rigidbody.
        roll = corner.Lean == 0f ? 0f : Mathf.MoveTowards(roll, EstimateRoll(), dt * 90f);
        float bank = corner.ModelLean(roll);
        model.localRotation = Quaternion.Euler(0, 180, bank);
        // Preserve the original handlebar travel at full lock so both grips stay within reach.
        pivot.localRotation = Quaternion.Euler(0, Mathf.Clamp(turn / Constants.Steering, -1f, 1f) * 20.8f, 0);
        if (Core.DebugEnabled && rider && Time.unscaledTime >= nextTrace)
        {
            nextTrace = Time.unscaledTime + .5f;
            Core.Trace($"Cornering local={bike.LocalPlayerIsDriver} speed={speed:F1} road={roadSpeed:F1} input={input:F2} steer={turn:F1}/{limit:F1} yaw={yaw:F1} lean={corner.Lean:F1} roll={roll:F1} model={bank:F1}");
        }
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

    private float EstimateRoll()
    {
        // Wheel.FixedUpdateWheel already positions the hidden donor hubs. Reading
        // transforms avoids marshalling WheelHit through the crashing IL2CPP wrapper.
        var frame = bike.transform;
        var suspension = new SuspensionRoll();
        foreach (var hub in hubs)
        {
            if (!hub) return 0f;
            var local = frame.InverseTransformPoint(hub.position);
            suspension.Add(local.x, local.y);
        }
        return suspension.Degrees;
    }
}
