using System;

namespace Bruhthrrr;

// Per vehicle. The biker recording is a performance, not a loop.
// Trigger only on a new pull away, with a separate release and cooldown.
internal sealed class EngineEnvelope
{
    private bool armed = true;
    private float cooldown;
    private float remaining;
    private float previousSpeed;
    private float acceleration;

    internal bool Resting => cooldown <= 0 && Load <= 0 && Gain <= 0;
    internal float Load { get; private set; }
    internal float Gain { get; private set; }

    internal bool Step(float dt, bool occupied, bool local, float throttle, float speed, bool braking)
    {
        if (dt <= 0) return false;
        cooldown -= dt;
        remaining -= dt;
        // Only the driver has actual throttle. Estimate remote load from
        // replicated motion without transmitting additional inputs.
        float slope = Math.Clamp((speed - previousSpeed) / dt, -20f, 20f);
        previousSpeed = speed;
        acceleration += (slope - acceleration) * Math.Min(1f, dt * 5f);
        float demand = local ? throttle : Math.Clamp(acceleration / 8f, 0f, 1f);
        if (!occupied || braking || speed < -1f || demand < 0f) demand = 0f;
        Load = Approach(Load, demand, dt * (demand > Load ? 5f : 3f));

        if (demand < .12f)
        {
            armed = true;
            remaining = 0;
        }
        bool start = armed && demand >= .45f && speed < 12f && cooldown <= 0 && Gain == 0;
        if (demand >= .45f) armed = false;
        if (start)
        {
            cooldown = 5f;
            remaining = 1.55f;
        }
        float target = remaining > 0 ? Load * Math.Clamp(remaining / .55f, 0f, 1f) : 0;
        Gain = Approach(Gain, target, dt * (target > Gain ? 6f : 4f));
        return start;
    }

    private static float Approach(float value, float target, float delta) =>
        value < target ? Math.Min(target, value + delta) : Math.Max(target, value - delta);
}
