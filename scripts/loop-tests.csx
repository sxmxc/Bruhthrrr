using System;
using ScheduleOne.Audio;
using UnityEngine;

namespace UnityEngine
{
    public static class AudioSettings { public static double dspTime; }
    public sealed class AudioSource
    {
        public readonly AudioSource clip;
        public readonly int frequency = 44100;
        public int timeSamples;
        public bool isPlaying, FailSeek;
        public float Pitch;
        public double Start;
        public int Plays;
        public AudioSource() => clip = this;
        public void PlayScheduled(double when)
        {
            if (isPlaying || when <= AudioSettings.dspTime)
                throw new Exception("Reused a live source or scheduled in the past");
            Start = when;
            isPlaying = true;
            Plays++;
            if (FailSeek) timeSamples = 0;
        }
        public void Tick(float dt)
        {
            if (isPlaying && AudioSettings.dspTime > Start)
                timeSamples += (int)Math.Round(Math.Min(dt, AudioSettings.dspTime - Start) * Pitch * frequency);
        }
    }
}

namespace ScheduleOne.Audio
{
    public sealed class AudioSourceController
    {
        public readonly AudioSource _audioSource = new();
        public float VolumeMultiplier;
        public float PitchMultiplier { set => _audioSource.Pitch = value; }
        public static implicit operator bool(AudioSourceController c) => c != null;
        public void Stop() => _audioSource.isPlaying = false;
    }
}

namespace Bruhthrrr
{
    public static class LoopTests
    {
        public static void Run()
        {
            foreach (int fps in new[] { 20, 60, 144 })
            {
                var a = new AudioSourceController();
                var b = new AudioSourceController();
                var engine = new EngineEnvelope();
                var loop = new EngineLoop(a, b);
                float dt = 1f / fps;
                int overlaps = 0;
                void Tick(float gas, float speed, bool brake = false, bool occupied = true)
                {
                    AudioSettings.dspTime += dt;
                    a._audioSource.Tick(dt);
                    b._audioSource.Tick(dt);
                    engine.Step(dt, occupied, true, gas, speed, brake);
                    loop.Update(engine, 1.155f);
                    float Check(AudioSourceController c)
                    {
                        var s = c._audioSource;
                        if (!s.isPlaying || c.VolumeMultiplier == 0) return 0;
                        float time = (float)s.timeSamples / s.frequency;
                        if (time is not (>= 6.16f and <= 8.318f or >= 21.85f and <= 23.278f or >= 33.66f and <= 34.71f))
                            throw new Exception("Audio outside engine section");
                        return c.VolumeMultiplier;
                    }
                    float left = Check(a), right = Check(b);
                    if (left * right > 0) overlaps++;
                    if (occupied && a._audioSource.Plays > 1 && left + right <= 0)
                        throw new Exception($"Silent loop at {fps} FPS during {engine.Note}");
                }
                for (int i = 0; i < 4 * fps; i++) Tick(0, 0);
                if (engine.Note != EngineNote.Idle || overlaps == 0) throw new Exception("Idle loop failed");
                for (int i = 0; i < 3 * fps; i++) Tick(1, 26 * i * dt);
                if (engine.Note != EngineNote.Pull || a._audioSource.Pitch < 1.5f)
                    throw new Exception("Missing acceleration or pitch tuning");
                for (int i = 0; i < 3 * fps; i++) Tick(1, 78);
                if (engine.Note != EngineNote.Cruise || engine.Gain != 0)
                    throw new Exception("Held gas at steady speed did not settle into cruise");
                for (int i = 0; i < 4 * fps; i++) Tick(0, 50);
                if (engine.Note != EngineNote.Cruise || engine.Pitch >= 1.2f)
                    throw new Exception("Cruise did not ease off");
                for (int i = 0; i < fps; i++) Tick(0, 0, true);
                if (engine.Note != EngineNote.Idle) throw new Exception("Braking failed");
                for (int i = 0; i < fps; i++) Tick(0, 0, false, false);
                if (a._audioSource.isPlaying || b._audioSource.isPlaying || !engine.Resting)
                    throw new Exception("Loop survived exit");

                a._audioSource.FailSeek = b._audioSource.FailSeek = true;
                bool rejected = false;
                try
                {
                    for (int i = 0; i < fps; i++)
                    {
                        AudioSettings.dspTime += dt;
                        engine.Step(dt, true, true, 1, 20, false);
                        loop.Update(engine, 1f);
                    }
                }
                catch (InvalidOperationException) { rejected = true; }
                loop.Stop();
                if (!rejected) throw new Exception("Failed seek did not request native fallback");
            }
        }
    }
}
