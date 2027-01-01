using System;
using Bruhthrrr.Utils;

namespace Bruhthrrr;

internal static class Cornering
{
    // The game already eases the steering. Apply that angle directly to the model
    // so the bars and rider always straighten and reverse on the same frame.
    internal static float Lean(float speed, float turn, bool local)
    {
        // The game can leave the last three degrees unsent to observers.
        if (!local && Math.Abs(turn) <= 3f) return 0f;
        float limit = speed < 0f ? 3f : Constants.MaxLean;
        return -Math.Clamp(turn, -limit, limit) * Math.Min(1f, Math.Abs(speed) / Constants.TopSpeed);
    }
}
