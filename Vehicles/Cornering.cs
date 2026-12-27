using System;
using Bruhthrrr.Utils;

namespace Bruhthrrr;

// Only the visual model banks. The native vehicle continues to steer and simulate all four contacts.
internal sealed class Cornering
{
    private float velocity;
    internal float Lean { get; private set; }

    internal static float Lock(float speed, float steering, float gearing)
    {
        float t = Math.Clamp(Math.Abs(speed) / (Constants.TopSpeed * gearing), 0f, 1f);
        float angle = Constants.Steering + (16f - Constants.Steering) * t * t * (3f - 2f * t);
        return Math.Min(Constants.Steering, angle * steering);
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
        float change = (velocity + rate * offset) * dt;
        float decay = (float)Math.Exp(-rate * dt);
        Lean = target + (offset + change) * decay;
        velocity = (velocity - rate * change) * decay;
        if (target == 0f && Math.Abs(Lean) < .01f && Math.Abs(velocity) < .1f)
            Lean = velocity = 0f;
    }
}
