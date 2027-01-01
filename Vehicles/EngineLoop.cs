using ScheduleOne.Audio;
using UnityEngine;

namespace Bruhthrrr;

// Crossfade two copies of the biker stream. The playback cursor determines
// when a section ends, so a slow frame cannot invalidate the whole engine.
internal sealed class EngineLoop
{
    private sealed class Voice
    {
        private readonly AudioSourceController layer;
        private readonly AudioSource source;
        private float start, end, cursor;
        private double lastProgress;
        internal bool Idle { get; private set; }
        internal bool Active { get; private set; }
        internal float Fade => Idle ? .12f : .16f;
        internal float Elapsed => Math.Max(0f, cursor - start);
        internal float Remaining => end - cursor;

        internal Voice(AudioSourceController layer)
        {
            this.layer = layer;
            layer.SetBaseVolume(.24f);
            layer.SetBasePitch(1f);
            source = layer._audioSource;
        }

        internal void Start(bool idle, float pitch)
        {
            Idle = idle;
            (start, end) = idle ? (33.66f, 34.70905f) : (21.85f, 23.27773f);
            cursor = start;
            lastProgress = AudioSettings.dspTime;
            layer.VolumeMultiplier = 0;
            layer.PitchMultiplier = idle ? .94f : pitch;
            source.timeSamples = (int)Math.Round(start * source.clip.frequency);
            layer.Play();
            Active = true;
        }

        internal void Read(float pitch)
        {
            if (!Active) return;
            if (!Idle) layer.PitchMultiplier = pitch;
            float position = (float)source.timeSamples / source.clip.frequency;
            if (position > cursor && position >= start) lastProgress = AudioSettings.dspTime;
            cursor = position;
            if (cursor >= end || !source.isPlaying || AudioSettings.dspTime - lastProgress > .5)
                Stop();
        }

        internal void Mix(float volume)
        {
            if (Active) layer.VolumeMultiplier = Elapsed > 0f ? volume * (Idle ? 2.1f : 1f) : 0f;
        }

        internal void Stop()
        {
            if (Active && layer) layer.Stop();
            Active = false;
        }
    }

    private Voice current, next;

    internal EngineLoop(AudioSourceController first, AudioSourceController second)
    {
        current = new Voice(first);
        next = new Voice(second);
    }

    internal void Update(EngineEnvelope engine, float tuning)
    {
        if (engine.Volume <= 0) { Stop(); return; }

        // The moving section peaks near 243 Hz. Keep it near the 170-210 Hz rev.
        float pitch = Math.Clamp(engine.Pitch + .2f * (tuning - 1f), .60f, .86f);
        float volume = engine.Volume * (1f - .5f * engine.Gain);
        current.Read(pitch);
        next.Read(pitch);
        if (next.Active && (!current.Active || next.Elapsed >= current.Fade))
        {
            current.Stop();
            (current, next) = (next, current);
        }
        if (!current.Active) current.Start(engine.Idle, pitch);
        if (!next.Active && (current.Remaining <= current.Fade || current.Idle != engine.Idle))
            next.Start(engine.Idle, pitch);

        float blend = next.Active ? next.Elapsed / current.Fade : 0f;
        current.Mix(volume * (1f - blend));
        next.Mix(volume * blend);
    }

    internal void Stop()
    {
        current.Stop();
        next.Stop();
    }
}
