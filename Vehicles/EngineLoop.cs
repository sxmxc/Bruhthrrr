using ScheduleOne.Audio;
using UnityEngine;

namespace Bruhthrrr;

// Crossfade two copies of the biker stream. The playback cursor determines
// when a section ends, so a slow frame cannot invalidate the whole engine.
internal sealed class EngineLoop
{
    // Relative to the -18.5 dB rev, the idle section measures -25 dB and
    // the road section -16.5 dB. Match them before the crossfade.
    private const float IdleTrim = 2.1f, RoadTrim = .7943f;

    private sealed class Voice
    {
        private readonly AudioSourceController layer;
        private readonly AudioSource source;
        private float begin, end, cursor;
        internal bool Idle { get; private set; }
        internal float Fade => Idle ? .12f : .16f;
        private double lastProgress;
        internal bool Active { get; private set; }
        internal float Elapsed => Math.Max(0f, cursor - begin);
        internal float Remaining => end - cursor;

        internal Voice(AudioSourceController layer)
        {
            this.layer = layer;
            layer.SetBasePitch(1f);
            source = layer._audioSource;
        }

        internal void Start(EngineEnvelope engine)
        {
            Idle = engine.Idle;
            (begin, end) = Idle ? (33.66f, 34.70905f) : (21.85f, 23.27773f);
            cursor = begin;
            lastProgress = AudioSettings.dspTime;
            layer.VolumeMultiplier = 0;
            layer.SetBaseVolume(MotorcycleAudio.EngineVolume * (Idle ? IdleTrim : RoadTrim));
            layer.PitchMultiplier = Idle ? .85f : engine.Pitch;
            source.timeSamples = (int)Math.Round(begin * source.clip.frequency);
            layer.Play();
            Active = true;
        }

        internal void Read(float pitch)
        {
            if (!Active) return;
            if (!Idle) layer.PitchMultiplier = pitch;
            float position = (float)source.timeSamples / source.clip.frequency;
            if (position > cursor && position >= begin) lastProgress = AudioSettings.dspTime;
            cursor = position;
            if (cursor >= end || !source.isPlaying || AudioSettings.dspTime - lastProgress > .5)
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

    internal void Update(EngineEnvelope engine)
    {
        if (engine.Volume <= 0) { Stop(); return; }

        // Equal-power crossfade with the rev, which has independent phase.
        float volume = engine.Volume * (float)Math.Sqrt(1f - engine.Gain * engine.Gain);
        current.Read(engine.Pitch);
        next.Read(engine.Pitch);
        if (next.Active && (!current.Active || next.Elapsed >= current.Fade))
        {
            current.Stop();
            (current, next) = (next, current);
        }
        if (!current.Active) current.Start(engine);
        if (!next.Active && (current.Idle != engine.Idle || current.Remaining <= current.Fade))
            next.Start(engine);

        float blend = next.Active ? next.Elapsed / current.Fade : 0f;
        current.Mix(volume * (float)Math.Sqrt(1f - blend));
        next.Mix(volume * (float)Math.Sqrt(blend));
    }

    internal void Stop()
    {
        current.Stop();
        next.Stop();
    }
}
