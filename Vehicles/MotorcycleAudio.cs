using ScheduleOne.Audio;
using ScheduleOne.DevUtilities;
using ScheduleOne.UI;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;
using UnityEngine;

namespace Bruhthrrr;

internal sealed class MotorcycleAudio
{
    private const string RevName = "Chopper Rev", First = "Chopper Engine A", Second = "Chopper Engine B";
    private readonly VehicleSound sound;
    private readonly AudioSourceController? rev;
    private readonly EngineEnvelope envelope = new();
    private readonly float nativeVolume;
    private EngineLoop? loop;
    private bool playing, loggedThrottle;

    internal static void Prepare(VehicleSound sound, Motorbike source)
    {
        // The inactive prefab has not run AudioSourceController.Awake yet.
        var audio = source.BurnoutController.GetComponent<AudioSource>();
        if (!audio || !audio.clip || audio.clip.name != "BurnoutSFX" || audio.loop)
            throw new InvalidOperationException("Biker rev unavailable. Using the native engine only.");

        void Layer(string name)
        {
            var child = UnityEngine.Object.Instantiate(sound.EngineLoopSource.gameObject, sound.transform, false);
            var layer = child.GetComponent<AudioSource>();
            layer.playOnAwake = false;
            layer.loop = false;
            layer.clip = audio.clip;
            layer.spatialBlend = 1f;
            layer.dopplerLevel = 0f;
            layer.minDistance = 3f;
            layer.maxDistance = 48f;
            child.name = name;
        }
        Layer(RevName);
        if (audio.clip.frequency == 44100 && Mathf.Abs(audio.clip.length - 35.527f) < .05f)
        {
            Layer(First);
            Layer(Second);
        }
        Core.Log($"Native rev {audio.clip.name}, {audio.clip.length:F2}s, {audio.clip.frequency} Hz, loop={audio.loop}");
    }

    internal MotorcycleAudio(LandVehicle bike)
    {
        sound = bike.GetComponentInChildren<VehicleSound>(true);
        nativeVolume = sound.EngineVolumeMultiplier;
        AudioSourceController? Layer(string name, float volume)
        {
            var child = sound.transform.Find(name);
            if (!child) return null;
            var layer = child.GetComponent<AudioSourceController>();
            layer.VolumeMultiplier = 0f;
            layer.SetBaseVolume(volume);
            layer._randomizePitch = false;
            layer.SetBasePitch(1f);
            return layer;
        }

        rev = Layer(RevName, .27f);
        if (rev == null) return;
        sound.EngineStartSource.SetBaseVolume(0f);
        var first = Layer(First, .24f);
        var second = Layer(Second, .24f);
        if (first != null && second != null)
        {
            loop = new EngineLoop(first, second);
            // Leave VehicleSound in charge of ignition, impacts and the handbrake.
            sound.EngineVolumeMultiplier = 0f;
        }
        else Core.Log("Motorcycle loop unavailable. Keeping the native engine with biker revs.");
    }

    internal void Update(LandVehicle bike)
    {
        if (rev == null || (!bike.IsOccupied && !playing && envelope.Resting)) return;
        if (Singleton<PauseMenu>.InstanceExists && Singleton<PauseMenu>.Instance.IsPaused)
        {
            // A queued DSP start can expire while the menu pauses the controllers.
            Stop();
            return;
        }
        var trigger = envelope.Step(Time.deltaTime, bike.IsOccupied, bike.LocalPlayerIsDriver,
            bike.currentThrottle, bike.Speed_Kmh, bike.BrakesApplied);
        if (loop is { } engine)
        {
            try { engine.Update(envelope, sound.EnginePitchMultiplier); }
            catch (Exception ex)
            {
                sound.EngineVolumeMultiplier = nativeVolume;
                engine.Stop();
                loop = null;
                Core.Warn("Motorcycle loop unavailable, restored native engine", ex);
            }
        }
        if (!playing && trigger == Rev.None) return;
        rev.PitchMultiplier = .92f + .09f * envelope.Load + .06f * Mathf.Clamp01(bike.Speed_Kmh / Mathf.Max(1f, bike.TopSpeed));
        rev.VolumeMultiplier = envelope.Gain;
        if (trigger != Rev.None)
        {
            rev.Play();
            // Enforce the cutoff on the audio clock even if the next frame stalls.
            rev._audioSource.SetScheduledEndTime(UnityEngine.AudioSettings.dspTime + EngineEnvelope.Duration);
            playing = true;
            if (trigger == Rev.Startup) loggedThrottle = false;
            if (bike.LocalPlayerIsDriver && (trigger == Rev.Startup || !loggedThrottle))
            {
                Core.Log($"{trigger} rev started, source playing={rev.IsPlaying}, motorcycle loop={loop != null}.");
                if (trigger == Rev.Throttle) loggedThrottle = true;
            }
            else if (Core.DebugEnabled)
                Core.Trace($"{trigger} rev, playing={rev.IsPlaying}, throttle={bike.currentThrottle:F2}, speed={bike.Speed_Kmh:F1}.");
        }
        else if (envelope.Gain <= 0) StopRev();
    }

    private void StopRev()
    {
        if (playing && rev != null) rev.Stop();
        playing = false;
    }

    internal void Stop()
    {
        loop?.Stop();
        StopRev();
    }
}
