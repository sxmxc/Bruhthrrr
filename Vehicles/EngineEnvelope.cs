using System;

namespace Bruhthrrr;

internal enum Rev { None, Startup, Throttle }

internal sealed class EngineEnvelope
{
    private bool running, pressed;
    private float previousSpeed, acceleration, remoteDelay, steadyTime;
    private Rev pending;
    // Play the same first 0.8 seconds of BurnoutSFX more slowly. Squeal starts at 0.9.
    internal const float RevPitch = .85f;
    internal const float Duration = .8f / RevPitch;
    private float remaining;

    internal bool Resting => !running && load <= 0 && Gain <= 0 && Volume <= 0;
    private float load;
    internal bool Idle { get; private set; } = true;
    internal float Gain { get; private set; }
    internal float Pitch { get; private set; }
    internal float Volume { get; private set; }

    internal void CancelRev()
    {
        pending = Rev.None;
        remaining = Gain = 0f;
    }

    internal Rev Step(float dt, bool occupied, bool local, float throttle, float speed, bool braking)
    {
        if (dt <= 0) return Rev.None;
        bool startup = occupied && !running;
        running = occupied;

        // Only the driver has throttle input. Filter replicated speed changes on other peers.
        float slope = Math.Clamp((speed - previousSpeed) / dt, -20f, 20f);
        previousSpeed = speed;
        acceleration = startup || !occupied ? 0 : acceleration + (slope - acceleration) * Math.Min(1f, dt * 5f);
        float demand = local ? Math.Clamp(throttle, 0f, 1f) : Math.Clamp(acceleration / 8f, 0f, 1f);
        bool stopping = !occupied || braking || speed < -1f || (local && throttle < -.05f);
        if (stopping) demand = 0;
        float kph = Math.Abs(speed);
        // A held key can mean cruising at the speed limit. Ease off after a
        // sustained plateau, and open up again when the bike gains speed.
        if (startup || stopping || kph < 15f || demand < .1f || acceleration > 2f)
            steadyTime = 0f;
        else if (acceleration < .8f)
            steadyTime = Math.Min(1f, steadyTime + dt);
        if (steadyTime >= 1f) demand = Math.Min(.18f, demand);
        load = Approach(load, demand, dt * (demand > load ? 5f : 3f));

        Idle = kph < (Idle ? 5f : 3f) && load < .1f;
        // The driving section peaks at 243 Hz. Keep its upper end near the slowed rev.
        Pitch = .50f + .15f * Math.Min(1f, kph / 60f) + .05f * load;
        Volume = Approach(Volume, occupied ? 1f : 0f, dt * 4f);

        remaining -= dt;
        remoteDelay -= dt;
        if (demand <= .05f) pressed = false;
        bool press = !pressed && demand >= (local ? .1f : .45f);
        if (press) pressed = true;

        if (startup) pending = Rev.Startup;
        else if (stopping)
        {
            pending = Rev.None;
            remaining = 0;
        }
        else if (press && (local || remoteDelay <= 0)) pending = Rev.Throttle;

        // Fade the same source before restarting, even when a tap lands during startup.
        if (pending != Rev.None)
        {
            if (Gain > 0)
            {
                Gain = Approach(Gain, 0, dt * 25f);
                return Rev.None;
            }
            var trigger = pending;
            pending = Rev.None;
            remoteDelay = 2f;
            remaining = Duration;
            Gain = Math.Min(1f, dt * 8f);
            return trigger;
        }

        float target = Math.Clamp(remaining / .25f, 0f, 1f);
        Gain = Approach(Gain, target, dt * (target > Gain ? 8f : 4f));
        return Rev.None;
    }

    private static float Approach(float value, float target, float delta) =>
        value < target ? Math.Min(target, value + delta) : Math.Max(target, value - delta);
}
