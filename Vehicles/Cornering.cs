using System;
using Bruhthrrr.Utils;

namespace Bruhthrrr;

// Only the visual model banks. The native vehicle continues to steer and simulate all four contacts.
internal sealed class Cornering
{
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
        Math.Abs(input) < .05f || (Math.Abs(turn) > 1f && input * turn < 0f) ? 0f : input;

    internal void Step(float dt, float speed, float input)
    {
        if (dt <= 0f) return;
        // Road speed, independent of the transmission. Fade to upright at a stop.
        float kph = Math.Abs(speed);
        // Reach 16 degrees at 20 km/h, 28 at 40, then taper to full lean at 60.
        float bank = kph <= 20f ? .8f * kph :
            kph <= 40f ? 16f + .6f * (kph - 20f) : 28f + .3f * (kph - 40f);
        bank = Math.Min(bank, speed < 0f ? 3f : Constants.MaxLean);

        // Move only toward the requested angle, including during a quick countersteer.
        float target = -bank * Math.Clamp(input, -1f, 1f);
        float delta = Math.Clamp(target - Lean, -100f * dt, 100f * dt);
        Lean += delta;
    }
}
