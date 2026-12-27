using System;
using ScheduleOne.Vehicles;
using UnityEngine;

namespace Bruhthrrr;

// The visible lamp is a single material slot on the bars. The donor's headlight
// renderers are hidden, but its repositioned light still supplies the beam.
internal sealed class Headlamp
{
    private readonly LandVehicle bike;
    private readonly MeshRenderer? lens;
    private readonly int slot;
    private readonly MaterialPropertyBlock stock = new(), tint = new();
    private readonly float intensity;
    private Light? beam;
    private Color original;
    private string? applied;
    private float nextRead;

    internal Headlamp(LandVehicle vehicle, Transform model)
    {
        bike = vehicle;
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.name != "Chopper_Handlebars01_LOD0") continue;
            var materials = renderer.sharedMaterials;
            for (slot = 0; slot < materials.Length; slot++)
            {
                var material = materials[slot];
                if (!material || !material.name.StartsWith("Headlight_Round", StringComparison.Ordinal)) continue;
                lens = renderer;
                intensity = material.GetColor("_EmissiveColor").maxColorComponent;
                return;
            }
        }
        Core.Trace("Chopper headlamp material unavailable. Only the beam can be tinted.");
    }

    internal void Update()
    {
        if (Time.unscaledTime < nextRead) return;
        nextRead = Time.unscaledTime + .1f;
        var value = Xenon.Shown!(bike, "xenon");
        if (string.IsNullOrEmpty(value) || !bike.lights.HeadlightsOn)
        {
            Restore();
            return;
        }
        if (value == applied && (!Xenon.NeedsBeam || beam)) return;
        if (!ColorUtility.TryParseHtmlString("#" + value, out var color))
        {
            Restore();
            return;
        }

        if (Xenon.NeedsBeam)
        {
            if (beam == null)
            {
                beam = bike.lights.headLightSources[0].GetComponent<Light>();
                original = beam.color;
            }
            beam.color = color;
        }
        if (lens != null)
        {
            if (applied == null)
            {
                lens.GetPropertyBlock(stock, slot);
                lens.GetPropertyBlock(tint, slot);
            }
            tint.SetColor("_EmissiveColor", new Color(color.r * intensity, color.g * intensity, color.b * intensity, 0f));
            tint.SetColor("_BaseColor", color);
            lens.SetPropertyBlock(tint, slot);
        }
        applied = value;
    }

    internal void Restore()
    {
        if (beam != null) beam.color = original;
        beam = null;
        if (applied != null && lens != null) lens.SetPropertyBlock(stock.isEmpty ? null : stock, slot);
        applied = null;
    }
}
