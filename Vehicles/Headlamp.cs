using System;
using ScheduleOne.Lighting;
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
    private const float MaxLensEmission = 4f;
    private readonly float intensity;
    private VolumetricLightTracker? volume;
    private bool oldOverride, oldEnabled;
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
                // The stock HDR peak is about 63. Keep the lens below that without dimming the road.
                intensity = Math.Min(MaxLensEmission, material.GetColor("_EmissiveColor").maxColorComponent);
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

        // The car's volumetric cone can fill the camera when viewed head-on. The tracker
        // controls only the atmospheric effect, independently of the actual spotlight.
        if (applied == null)
        {
            volume = bike.lights.headLightSources[0].GetComponent<VolumetricLightTracker>();
            if (volume != null)
            {
                oldOverride = volume.Override;
                oldEnabled = volume.Enabled;
                volume.Override = true;
                volume.Enabled = false;
            }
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
        if (volume != null)
        {
            volume.Enabled = oldEnabled;
            volume.Override = oldOverride;
            volume = null;
        }
        if (applied != null && lens != null) lens.SetPropertyBlock(stock.isEmpty ? null : stock, slot);
        applied = null;
    }
}
