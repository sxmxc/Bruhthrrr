using System;
using ScheduleOne.Audio;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;
using UnityEngine;

namespace UnityEngine
{
    public static class AudioSettings { public static double dspTime; }
    public static class Time { public static float deltaTime; }
    public static class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Clamp01(float x) => Math.Clamp(x, 0, 1);
    }
    public enum AudioRolloffMode { Custom, Logarithmic }
    public class AudioClip { public int frequency = 44100; }
    public sealed class AudioSource
    {
        public AudioClip clip = new();
        public AudioRolloffMode rolloffMode;
        public int timeSamples;
        public bool isPlaying, playOnAwake = true, loop = true;
        public float Pitch, spatialBlend, dopplerLevel, minDistance, maxDistance;
        public double End = double.PositiveInfinity;
        public void SetScheduledEndTime(double when) => End = when;
        public void Tick()
        {
            if (AudioSettings.dspTime >= End) isPlaying = false;
            if (isPlaying) timeSamples += (int)Math.Round(Time.deltaTime * Pitch * clip.frequency);
        }
    }
}

namespace ScheduleOne.Audio
{
    public sealed class AudioSourceController
    {
        public readonly AudioSource _audioSource = new();
        public T GetComponent<T>() => (T)(object)_audioSource;
        public float VolumeMultiplier, BaseVolume;
        public bool _randomizePitch = true;
        public bool IsPlaying => _audioSource.isPlaying;
        public void SetBaseVolume(float value) => BaseVolume = value;
        public void SetBasePitch(float value) { }
        public float PitchMultiplier { set => _audioSource.Pitch = value; }
        public static implicit operator bool(AudioSourceController c) => c != null;
        public void Play() => _audioSource.isPlaying = true;
        public void Stop() => _audioSource.isPlaying = false;
    }
}

namespace ScheduleOne.UI { public class PauseMenu { public bool IsPaused; } }
namespace ScheduleOne.DevUtilities
{
    public static class Singleton<T> where T : new()
    {
        public static bool InstanceExists => true;
        public static T Instance = new();
    }
}
namespace ScheduleOne.Vehicles.Sound
{
    public class VehicleSound
    {
        public AudioSourceController EngineStartSource = new(), EngineIdleSource = new(), EngineLoopSource = new();
        public float EnginePitchMultiplier = 1.155f;
    }
}
namespace ScheduleOne.Vehicles
{
    public class Motorbike { public AudioSourceController BurnoutController = new(); }
    public class LandVehicle
    {
        public VehicleSound Sound = new();
        public T GetComponentInChildren<T>(bool all) => (T)(object)Sound;
        public bool IsOccupied = true, LocalPlayerIsDriver = true, BrakesApplied;
        public float currentThrottle, Speed_Kmh, TopSpeed = 78;
    }
}

namespace Bruhthrrr
{
    static class Core
    {
        public static bool DebugEnabled => false;
        public static void Trace(string text) { }
    }

    public static class LoopTests
    {
        public static void Run()
        {
            foreach (int fps in new[] { 20, 60, 144 })
            {
                var bike = new LandVehicle();
                var biker = new Motorbike();
                var sound = bike.Sound;
                var rev = sound.EngineStartSource;
                var a = sound.EngineIdleSource;
                var b = sound.EngineLoopSource;
                MotorcycleAudio.Prepare(sound, biker);
                var audio = new MotorcycleAudio(bike);
                Time.deltaTime = 1f / fps;
                int overlaps = 0;
                float pitch = 0;
                int idleFrames = 0;
                bool Tick(float gas, float speed, bool checkLevel = false)
                {
                    AudioSettings.dspTime += Time.deltaTime;
                    rev._audioSource.Tick();
                    a._audioSource.Tick();
                    b._audioSource.Tick();
                    bike.currentThrottle = gas;
                    bike.Speed_Kmh = speed;
                    audio.Update(bike);
                    bool Check(AudioSourceController controller)
                    {
                        var s = controller._audioSource;
                        if (s.clip != biker.BurnoutController._audioSource.clip || s.loop || s.playOnAwake ||
                            s.rolloffMode != AudioRolloffMode.Logarithmic || controller._randomizePitch) throw new Exception("Incorrect engine source on Chopper");
                        if (!s.isPlaying || controller.VolumeMultiplier == 0) return false;
                        if (controller == rev)
                        {
                            if (s.Pitch != .85f) throw new Exception("Startup or throttle rev sped up");
                            return true;
                        }
                        float time = (float)s.timeSamples / s.clip.frequency;
                        if (time is >= 21.85f and <= 23.278f)
                        {
                            if (s.Pitch < .50f || s.Pitch > .701f) throw new Exception("Driving pitch outside rev range");
                            pitch = s.Pitch;
                        }
                        else if (time is >= 33.66f and <= 34.71f)
                        {
                            if (s.Pitch != .85f) throw new Exception("Wrong idle pitch");
                            idleFrames++;
                        }
                        else throw new Exception("Wrong engine section");
                        return true;
                    }
                    Check(rev);
                    bool left = Check(a), right = Check(b);
                    if (left && right) overlaps++;
                    // Combine playback gains with the measured levels of the source sections.
                    double Power(AudioSourceController c, double db) => c.IsPlaying
                        ? Math.Pow(c.BaseVolume * c.VolumeMultiplier, 2) * Math.Pow(10, db / 10) : 0;
                    double LoopPower(AudioSourceController c) =>
                        Power(c, c._audioSource.timeSamples > 30 * 44100 ? -25 : -16.5);
                    double power = Power(rev, -18.5) + LoopPower(a) + LoopPower(b);
                    if (checkLevel && Math.Abs(10 * Math.Log10(power) + 30.5) > .5)
                        throw new Exception($"Uneven engine level at {fps} FPS, gas {gas}, speed {speed}");
                    return power > 0;
                }

                Tick(0, 0);
                if (!rev.IsPlaying) throw new Exception("Missing startup");
                for (int i = 0; i < 4 * fps; i++)
                    if (!Tick(0, 0, i > fps / 4)) throw new Exception("Silent idle");
                if (overlaps == 0 || pitch != 0 || idleFrames == 0) throw new Exception("Idle crossfade");
                for (int i = 0; i < 3 * fps; i++)
                    if (!Tick(1, 26f * i / fps, true)) throw new Exception("Silent acceleration");
                float pull = pitch;
                if (Math.Abs(pull - .70f) > .001f) throw new Exception("Wrong full throttle pitch");
                for (int i = 0; i < 45 * fps; i++)
                    if (!Tick(1, 78, true)) throw new Exception("Silent cruise");
                if (pitch >= pull || rev.IsPlaying) throw new Exception("Held gas did not settle into cruise");

                float cruise = pitch;
                for (int i = 0; i < 3 * fps; i++) Tick(0, 78 - 24f * i / fps, true);
                if (pitch >= cruise || pitch > .52f) throw new Exception("Coast did not settle");
                idleFrames = 0;
                for (int i = 0; i < fps; i++) Tick(0, 0, true);
                if (idleFrames == 0) throw new Exception("Failed to return to idle");
                for (int i = 0; i < 2 * fps; i++) Tick(i == 0 ? 1 : 0, 50, true);

                // Late frame past the cut, then a stream reset before the requested section.
                foreach (float position in new[] { 24.73f, 9.77f })
                {
                    a._audioSource.timeSamples = b._audioSource.timeSamples = (int)(position * 44100);
                    Tick(0, 50);
                    for (int i = 0; i < fps; i++) Tick(0, 50);
                    if (!Tick(0, 50) || pitch > .701f) throw new Exception("Lost engine after cursor jump");
                }
                var pause = ScheduleOne.DevUtilities.Singleton<ScheduleOne.UI.PauseMenu>.Instance;
                pause.IsPaused = true;
                if (Tick(0, 50)) throw new Exception("Still playing on pause");
                pause.IsPaused = false;
                Tick(0, 50);
                if (!Tick(0, 50)) throw new Exception("Failed to resume");
                bike.IsOccupied = false;
                for (int i = 0; i < fps; i++) Tick(0, 0);
                if (a.IsPlaying || b.IsPlaying || rev.IsPlaying) throw new Exception("Audio survived exit");
                bike.IsOccupied = true;
                Tick(0, 0);
                if (!Tick(0, 0) || !rev.IsPlaying) throw new Exception("Missing engine on remount");
            }
        }
    }
}
