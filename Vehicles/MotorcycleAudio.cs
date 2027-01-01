using ScheduleOne.Audio;
using ScheduleOne.DevUtilities;
using ScheduleOne.UI;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class MotorcycleAudio
{
    // The rev measures about -18.5 dB and the steady section -16.5 dB
    // (K-weighted). Trim the steady section by 2 dB before crossfading.
    private const float EngineVolume = .25f;
    private const float LoopTrim = .7943f;
    private readonly VehicleSound sound;
    private readonly AudioSourceController rev;
    private readonly EngineEnvelope envelope = new();
    private readonly EngineLoop loop;
    private bool playing;

    internal static void Prepare(VehicleSound sound, Motorbike source)
    {
        // The prefab is inactive. AudioSourceController caches its source in Awake.
        var clip = source.BurnoutController.GetComponent<AudioSource>().clip;
        void Replace(AudioSourceController controller)
        {
            var layer = controller.GetComponent<AudioSource>();
            layer.clip = clip;
            layer.playOnAwake = layer.loop = false;
            layer.spatialBlend = 1f;
            layer.dopplerLevel = 0f;
            layer.rolloffMode = AudioRolloffMode.Logarithmic;
            layer.minDistance = 3f;
            layer.maxDistance = 48f;
            controller._randomizePitch = false;
        }

        Replace(sound.EngineStartSource);
        Replace(sound.EngineIdleSource);
        Replace(sound.EngineLoopSource);
    }

    internal MotorcycleAudio(LandVehicle bike)
    {
        sound = bike.GetComponentInChildren<VehicleSound>(true);
        rev = sound.EngineStartSource;
        rev.SetBaseVolume(EngineVolume);
        sound.EngineIdleSource.SetBaseVolume(EngineVolume * LoopTrim);
        sound.EngineLoopSource.SetBaseVolume(EngineVolume * LoopTrim);
        rev.SetBasePitch(1f);
        loop = new EngineLoop(sound.EngineIdleSource, sound.EngineLoopSource);
    }

    internal void Update(LandVehicle bike)
    {
        if (!bike.IsOccupied && !playing && envelope.Resting) return;
        if (Singleton<PauseMenu>.InstanceExists && Singleton<PauseMenu>.Instance.IsPaused)
        {
            Stop();
            return;
        }
        var trigger = envelope.Step(Time.deltaTime, bike.IsOccupied, bike.LocalPlayerIsDriver,
            bike.currentThrottle, bike.Speed_Kmh, bike.BrakesApplied);
        loop.Update(envelope, sound.EnginePitchMultiplier);
        if (!playing && trigger == Rev.None) return;
        rev.PitchMultiplier = .92f + .09f * envelope.Load + .06f * Mathf.Clamp01(bike.Speed_Kmh / Mathf.Max(1f, bike.TopSpeed));
        rev.VolumeMultiplier = envelope.Volume * envelope.Gain;
        if (trigger != Rev.None)
        {
            rev.Play();
            // Enforce the cutoff on the audio clock even if the next frame stalls.
            rev._audioSource.SetScheduledEndTime(UnityEngine.AudioSettings.dspTime + EngineEnvelope.Duration);
            playing = true;
            if (Core.DebugEnabled)
                Core.Trace($"{trigger} rev, playing={rev.IsPlaying}, throttle={bike.currentThrottle:F2}, speed={bike.Speed_Kmh:F1}.");
        }
        else if (envelope.Gain <= 0) StopRev();
    }

    private void StopRev()
    {
        if (playing && rev) rev.Stop();
        playing = false;
    }

    internal void Stop()
    {
        loop.Stop();
        StopRev();
    }
}
