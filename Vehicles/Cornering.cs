using System;
using Bruhthrrr.Utils;

namespace Bruhthrrr;

// Measure the axle slope in chassis space. Averaging both axles cancels pitch,
// and equal suspension travel on a banked road gives zero roll.
internal struct SuspensionRoll
{
    private int left, right;
    private float span, rise;

    internal void Add(float x, float y)
    {
        if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y)) return;
        if (x < 0f) { left++; span -= x; rise += y; }
        else if (x > 0f) { right++; span += x; rise -= y; }
    }

    // In the bike's frame, a positive body roll puts the left hubs higher.
    internal float Degrees => left == 2 && right == 2 && span > .1f
        ? Math.Clamp((float)(Math.Atan2(rise, span) * 180 / Math.PI), -12f, 12f)
        : 0f;
}

// Only the visual model banks. The native vehicle continues to steer and simulate all four contacts.
internal sealed class Cornering
{
    private float velocity;
    internal float Lean { get; private set; }

    internal static float Lock(float speed, float steering, float gearing)
    {
        float stock = StockLock(speed);
        float tuned = Math.Min(Constants.Steering, StockLock(speed / gearing) * steering);
        // Fade extra lock by actual road speed, even with a longer transmission.
        float fade = Math.Clamp((Math.Abs(speed) - 20f) / 40f, 0f, 1f);
        return tuned - Math.Max(0f, tuned - stock) * fade * fade * (3f - 2f * fade);
    }

    private static float StockLock(float speed)
    {
        float t = Math.Clamp(Math.Abs(speed) / Constants.TopSpeed, 0f, 1f);
        return Constants.Steering + (16f - Constants.Steering) * t * t * (3f - 2f * t);
    }

    // The native steering RPC can leave up to three degrees unsent on release.
    internal static float RemoteInput(float turn, float limit) =>
        Math.Sign(turn) * Math.Clamp((Math.Abs(turn) - 3f) / Math.Max(1f, limit - 3f), 0f, 1f);

    // Centre first if the wheels are still turned the other way.
    internal static float DriverInput(float input, float turn) =>
        Math.Abs(turn) > 1f && input * turn < 0f ? 0f : input;

    internal float ModelLean(float roll)
    {
        float correction = Math.Clamp(roll, -12f, 12f) * Math.Min(1f, Math.Abs(Lean) / 12f);
        return Math.Clamp(Lean - correction, -Constants.MaxLean, Constants.MaxLean);
    }

    internal void Step(float dt, float speed, float input, float yawRate)
    {
        if (dt <= 0f) return;
        // Road speed, independent of the transmission. Fade to upright at a stop.
        float kph = Math.Abs(speed);
        // Reach 16 degrees at 20 km/h, 28 at 40, then taper to full lean at 60.
        float bank = kph <= 20f ? .8f * kph :
            kph <= 40f ? 16f + .6f * (kph - 20f) : 28f + .3f * (kph - 40f);
        bank = Math.Min(bank, speed < 0f ? 3f : Constants.MaxLean);

        // A sustained steering command holds the lean even as the front wheels self-centre.
        // Only count observed yaw in the commanded direction, never lean from a collision alone.
        float yaw = Math.Clamp(yawRate * Math.Sign(input) / 45f, 0f, 1f);
        float target = -bank * Math.Clamp(input, -1f, 1f) * (.9f + .1f * yaw);

        // Exact critically damped spring step. About 0.4 s to bank and 0.53 s to recover (95%).
        float rate = Math.Abs(target) < Math.Abs(Lean) && target * Lean >= 0f ? 9f : 12f;
        float offset = Lean - target;
        // A new target can leave the old spring velocity pointing away from it
        // or fast enough to cross it. Keep the solution monotone on release.
        float bound = -rate * offset;
        velocity = Math.Clamp(velocity, Math.Min(0f, bound), Math.Max(0f, bound));
        float change = (velocity + rate * offset) * dt;
        float decay = (float)Math.Exp(-rate * dt);
        Lean = target + (offset + change) * decay;
        velocity = (velocity - rate * change) * decay;
        if (target == 0f && Math.Abs(Lean) < .01f && Math.Abs(velocity) < .1f)
            Lean = velocity = 0f;
    }
}
