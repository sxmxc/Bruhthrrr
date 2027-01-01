using ScheduleOne.Audio;
using ScheduleOne.DevUtilities;
using ScheduleOne.UI;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class MotorcycleAudio
{
    internal const float EngineVolume = .25f;
    private readonly AudioSourceController rev;
    private readonly EngineEnvelope envelope = new();
    private readonly EngineLoop loop;
    private bool playing;

    internal static void Prepare(VehicleSound sound, Motorbike source)
    {
        // The prefab is inactive. AudioSourceController caches its source in Awake.
        var clip = source.BurnoutController.GetComponent<AudioSource>().clip;
        static bool HasSource(AudioSourceController controller) => controller && controller.GetComponent<AudioSource>();
        if (!clip || !sound || !HasSource(sound.EngineStartSource) ||
            !HasSource(sound.EngineIdleSource) || !HasSource(sound.EngineLoopSource))
            throw new InvalidOperationException("Missing Chopper engine clip or audio source.");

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

    internal MotorcycleAudio(VehicleSound sound)
    {
        rev = sound.EngineStartSource;
        rev.SetBaseVolume(EngineVolume);
        rev.SetBasePitch(1f);
        rev.PitchMultiplier = EngineEnvelope.RevPitch;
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
        loop.Update(envelope);
        if (!playing && trigger == Rev.None) return;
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
        envelope.CancelRev();
        loop.Stop();
        StopRev();
    }
}
