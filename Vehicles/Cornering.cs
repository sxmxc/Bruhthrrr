using System;
using Bruhthrrr.Utils;

namespace Bruhthrrr;

internal struct Cornering
{
    private float pose;
    internal readonly float Lean => -pose * Constants.MaxLean;
    internal readonly float Bars => pose * 20.8f;

    internal void Update(float axis, bool digital, float dt)
    {
        float target = digital ? Math.Sign(axis) : Math.Clamp(axis, -1f, 1f);
        // Halve the remaining distance every 50 ms, even across a full reversal.
        pose = target + (pose - target) * MathF.Pow(.5f, dt / .05f);
        if (Math.Abs(pose - target) < .001f) pose = target;
    }
}
