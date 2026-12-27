using ScheduleOne.Audio;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class MotorcycleAudio
{
    private const string RevName = "Chopper Rev";
    private readonly VehicleSound sound;
    private readonly AudioSourceController? rev;
    private readonly EngineEnvelope envelope = new();
    private bool playing, loggedThrottle;

    internal static void Prepare(VehicleSound sound, Motorbike source)
    {
        // The inactive prefab has not run AudioSourceController.Awake yet.
        var audio = source.BurnoutController.GetComponent<AudioSource>();
        if (!audio || !audio.clip || audio.clip.name != "BurnoutSFX" || audio.loop)
            throw new System.InvalidOperationException("Biker rev unavailable. Using the native engine only.");

        var child = UnityEngine.Object.Instantiate(sound.EngineLoopSource.gameObject, sound.transform, false);
        var layer = child.GetComponent<AudioSource>();
        layer.playOnAwake = false;
        layer.loop = false;
        layer.clip = audio.clip;
        layer.spatialBlend = 1f;
        layer.dopplerLevel = 0f;
        layer.minDistance = 3f;
        layer.maxDistance = 48f;
        child.name = RevName;
        Core.Log($"Native rev {layer.clip.name}, {layer.clip.length:F2}s, {layer.clip.frequency} Hz, loop={layer.loop}");
    }

    internal MotorcycleAudio(LandVehicle bike)
    {
        sound = bike.GetComponentInChildren<VehicleSound>(true);
        var child = sound.transform.Find(RevName);
        if (child)
        {
            rev = child.GetComponent<AudioSourceController>();
            rev.VolumeMultiplier = 0f;
            rev.SetBaseVolume(.27f);
            rev._randomizePitch = false;
            rev.SetBasePitch(1f);
            // VehicleSound still starts its idle and driving loops on ignition.
            sound.EngineStartSource.SetBaseVolume(0f);
        }
        else
        {
            sound.EnginePitchMultiplier = 1.18f;
            Core.Log("Biker rev unavailable. Using the donor engine.");
        }
    }

    internal void Update(LandVehicle bike)
    {
        if (rev == null || (!bike.IsOccupied && !playing && envelope.Resting)) return;
        var trigger = envelope.Step(Time.deltaTime, bike.IsOccupied, bike.LocalPlayerIsDriver,
            bike.currentThrottle, bike.Speed_Kmh, bike.BrakesApplied);
        float load = envelope.Load;
        // VehicleSound still interpolates its own speed curves and stops the loops.
        sound.EnginePitchMultiplier = .94f + .16f * load;
        sound.EngineVolumeMultiplier = .72f + .24f * load - .16f * envelope.Gain;
        if (!playing && trigger == Rev.None) return;
        rev.PitchMultiplier = .92f + .09f * load + .06f * Mathf.Clamp01(bike.Speed_Kmh / bike.TopSpeed);
        rev.VolumeMultiplier = envelope.Gain;
        if (trigger != Rev.None)
        {
            rev.Play();
            // Enforce the cutoff on the audio clock even if the next frame stalls.
            rev._audioSource.SetScheduledEndTime(AudioSettings.dspTime + EngineEnvelope.Duration);
            playing = true;
            if (trigger == Rev.Startup) loggedThrottle = false;
            if (bike.LocalPlayerIsDriver && (trigger == Rev.Startup || !loggedThrottle))
            {
                Core.Log($"{trigger} rev started, source playing={rev.IsPlaying}.");
                if (trigger == Rev.Throttle) loggedThrottle = true;
            }
            else if (Core.DebugEnabled)
                Core.Trace($"{trigger} rev, playing={rev.IsPlaying}, throttle={bike.currentThrottle:F2}, speed={bike.Speed_Kmh:F1}.");
        }
        else if (envelope.Gain <= 0) Stop();
    }

    internal void Stop()
    {
        if (playing && rev != null) rev.Stop();
        playing = false;
    }
}
