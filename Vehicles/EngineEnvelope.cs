using System;

namespace Bruhthrrr;

internal enum Rev { None, Startup, Throttle }
internal enum EngineNote { Idle, Cruise, Pull }

internal sealed class EngineEnvelope
{
    private bool running, pressed;
    private float previousSpeed, acceleration, remoteDelay, steadyTime;
    private Rev pending;
    // BurnoutSFX develops a tire squeal around 0.9 s. Leave room for pitch up to 1.07.
    internal const float Duration = .8f;
    private float remaining;

    internal bool Resting => !running && Load <= 0 && Gain <= 0 && Volume <= 0;
    internal float Load { get; private set; }
    internal float Gain { get; private set; }
    internal EngineNote Note { get; private set; }
    internal float Pitch { get; private set; } = .86f;
    internal float Volume { get; private set; }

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
        float load = steadyTime >= 1f ? .18f : demand;
        Load = Approach(Load, load, dt * (load > Load ? 5f : 3f));

        // Hysteresis keeps small throttle and speed fluctuations from swapping loops.
        if (Load >= (Note == EngineNote.Pull ? .22f : .42f)) Note = EngineNote.Pull;
        else if (kph >= (Note == EngineNote.Idle ? 5f : 3f)) Note = EngineNote.Cruise;
        else Note = EngineNote.Idle;
        float road = Math.Min(1f, kph / 60f);
        float pitch = Note == EngineNote.Idle ? .94f : .73f + .43f * road + .20f * Load;
        Pitch = Approach(Pitch, pitch, dt * (braking ? 2.4f : 1.4f));
        float level = .46f + .21f * road + .33f * Load;
        Volume = Approach(Volume, occupied ? level : 0f, dt * 4f);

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
