using S1API.Internal.Abstraction;
using S1API.Saveables;

namespace Bruhthrrr;

// S1API may discover the saveable after the first bike spawns, and reuse it on reload.
internal sealed class FinishSave : Saveable
{
    private static FinishSave? instance;
    private static Dictionary<string, int> pending = new();

    [SaveableField("biker_finishes")]
    private Dictionary<string, int> finishes = pending;

    internal FinishSave() => instance = this;
    private static Dictionary<string, int> Current => instance?.finishes ?? pending;

    internal static int Get(string guid) =>
        Current.TryGetValue(guid, out int variant) && variant is 2 or 4 or 5 ? variant : 0;

    internal static void Set(string guid, int variant)
    {
        if (variant == 0) Current.Remove(guid);
        else Current[guid] = variant;
    }

    protected override void OnLoaded() => finishes ??= new();

    internal static void Reset()
    {
        pending = new();
        if (instance is { } loaded) loaded.finishes = pending;
    }
}
