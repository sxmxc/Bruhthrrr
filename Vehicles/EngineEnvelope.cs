using System;

namespace Bruhthrrr;

internal enum Rev { None, Startup, Throttle }

internal sealed class EngineEnvelope
{
    private bool running, pressed;
    private float previousSpeed, acceleration, remoteDelay;
    private Rev pending;
    private float remaining, minimum;

    internal bool Resting => !running && Load <= 0 && Gain <= 0;
    internal float Load { get; private set; }
    internal float Gain { get; private set; }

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
        Load = Approach(Load, demand, dt * (demand > Load ? 5f : 3f));

        remaining -= dt;
        minimum -= dt;
        remoteDelay -= dt;
        if (demand <= .05f) pressed = false;
        bool press = !pressed && demand >= (local ? .1f : .45f);
        if (press) pressed = true;

        if (startup) pending = Rev.Startup;
        else if (stopping)
        {
            pending = Rev.None;
            remaining = minimum = 0;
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
            remaining = trigger == Rev.Startup ? 1.55f : 2.2f;
            minimum = trigger == Rev.Startup ? remaining : .8f;
            Gain = Math.Min(1f, dt * 8f);
            return trigger;
        }

        if (!pressed && minimum <= 0) remaining = 0;
        float target = Math.Clamp(remaining / .45f, 0f, 1f);
        Gain = Approach(Gain, target, dt * (target > Gain ? 8f : 4f));
        return Rev.None;
    }

    private static float Approach(float value, float target, float delta) =>
        value < target ? Math.Min(target, value + delta) : Math.Max(target, value - delta);
}
