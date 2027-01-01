using System;
using Bruhthrrr.Utils;

namespace Bruhthrrr;

internal static class Cornering
{
    // Visual only. A and W+A give the same pose. A stick can hold a partial lean.
    internal static float Lean(float current, float axis, bool digital, float dt)
    {
        float input = digital ? Math.Sign(axis) : Math.Clamp(axis, -1f, 1f);
        float pose = -input * Constants.MaxLean;
        float step = Constants.MaxLean * dt / .25f;
        return current + Math.Clamp(pose - current, -step, step);
    }
}
