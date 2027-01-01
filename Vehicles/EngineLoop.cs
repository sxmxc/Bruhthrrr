using ScheduleOne.Audio;
using UnityEngine;

namespace Bruhthrrr;

// Crossfade two copies of the biker stream. The playback cursor determines
// when a section ends, so a slow frame cannot invalidate the whole engine.
internal sealed class EngineLoop
{
    // BurnoutSFX, in seconds. Both voices use the same steady section.
    private const float Begin = 21.85f, End = 23.27773f, Fade = .16f;

    private sealed class Voice
    {
        private readonly AudioSourceController layer;
        private readonly AudioSource source;
        private float cursor;
        private double lastProgress;
        internal bool Active { get; private set; }
        internal float Elapsed => Math.Max(0f, cursor - Begin);
        internal float Remaining => End - cursor;

        internal Voice(AudioSourceController layer)
        {
            this.layer = layer;
            layer.SetBasePitch(1f);
            source = layer._audioSource;
        }

        internal void Start(float pitch)
        {
            cursor = Begin;
            lastProgress = AudioSettings.dspTime;
            layer.VolumeMultiplier = 0;
            layer.PitchMultiplier = pitch;
            source.timeSamples = (int)Math.Round(Begin * source.clip.frequency);
            layer.Play();
            Active = true;
        }

        internal void Read(float pitch)
        {
            if (!Active) return;
            layer.PitchMultiplier = pitch;
            float position = (float)source.timeSamples / source.clip.frequency;
            if (position > cursor && position >= Begin) lastProgress = AudioSettings.dspTime;
            cursor = position;
            if (cursor >= End || !source.isPlaying || AudioSettings.dspTime - lastProgress > .5)
                Stop();
        }

        internal void Mix(float volume)
        {
            if (Active) layer.VolumeMultiplier = Elapsed > 0f ? volume : 0f;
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

        // Limit the 243 Hz note to the peak of the throttle rev.
        float pitch = Math.Clamp(engine.Pitch + .2f * (tuning - 1f), .5f, .86f);
        // Equal-power crossfade with the rev, which has independent phase.
        float volume = engine.Volume * (float)Math.Sqrt(1f - engine.Gain * engine.Gain);
        current.Read(pitch);
        next.Read(pitch);
        if (next.Active && (!current.Active || next.Elapsed >= Fade))
        {
            current.Stop();
            (current, next) = (next, current);
        }
        if (!current.Active) current.Start(pitch);
        if (!next.Active && current.Remaining <= Fade)
            next.Start(pitch);

        float blend = next.Active ? next.Elapsed / Fade : 0f;
        current.Mix(volume * (float)Math.Sqrt(1f - blend));
        next.Mix(volume * (float)Math.Sqrt(blend));
    }

    internal void Stop()
    {
        current.Stop();
        next.Stop();
    }
}
