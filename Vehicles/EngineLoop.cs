using ScheduleOne.Audio;
using UnityEngine;

namespace Bruhthrrr;

// BurnoutSFX streams from disk. Alternate two silent seeks and fade only after
// the playback cursor reaches the requested section. Never loop the entire clip.
internal sealed class EngineLoop
{
    private sealed class Voice
    {
        private readonly AudioSourceController controller;
        private readonly AudioSource source;
        private double scheduled, lastProgress;
        private float start, end;
        internal EngineNote Note { get; private set; }
        internal float Fade => Note == EngineNote.Idle ? .12f : .16f;
        internal float Elapsed { get; private set; }
        internal float Remaining => end - start - Elapsed;
        internal bool Active { get; private set; }

        internal Voice(AudioSourceController layer)
        {
            controller = layer;
            source = layer._audioSource;
        }

        internal void Queue(EngineNote note, double when, float pitch)
        {
            Note = note;
            // Measured matching windows in the 44.1 kHz biker recording.
            (start, end) = note switch
            {
                EngineNote.Idle => (33.66f, 34.70905f),
                EngineNote.Cruise => (21.85f, 23.27773f),
                _ => (6.16f, 8.31796f)
            };
            scheduled = lastProgress = when;
            Elapsed = 0;
            controller.VolumeMultiplier = 0;
            controller.PitchMultiplier = pitch;
            source.timeSamples = (int)Math.Round(start * source.clip.frequency);
            source.PlayScheduled(when);
            Active = true;
        }

        internal void Read(double now, float pitch)
        {
            controller.PitchMultiplier = pitch;
            if (now < scheduled) return;
            float cursor = (float)source.timeSamples / source.clip.frequency;
            if (!source.isPlaying || cursor < start - .025f || cursor > end + .25f)
            {
                controller.VolumeMultiplier = 0;
                if (now - scheduled > .25)
                    throw new InvalidOperationException($"Biker {Note} seek failed at {cursor:F2}s.");
                return;
            }
            float position = Math.Max(0f, cursor - start);
            if (position > Elapsed) lastProgress = now;
            Elapsed = position;
            if (now - lastProgress > .25)
                throw new InvalidOperationException($"Biker {Note} playback stalled.");
        }

        internal void Mix(float gain)
        {
            // The tail of the recording is about 7 dB quieter than the driving sections.
            controller.VolumeMultiplier = Elapsed <= 0 || Remaining <= 0 ? 0 :
                gain * (Note == EngineNote.Idle ? 2.1f : 1f);
        }

        internal void Stop()
        {
            if (Active && controller) controller.Stop();
            Active = false;
        }
    }

    private Voice current, next;
    private const double Lead = .12;

    internal EngineLoop(AudioSourceController first, AudioSourceController second)
    {
        current = new Voice(first);
        next = new Voice(second);
    }

    internal void Update(EngineEnvelope engine, float tuning)
    {
        if (engine.Volume <= 0)
        {
            Stop();
            return;
        }

        double now = AudioSettings.dspTime;
        float pitch = Math.Clamp(engine.Pitch * tuning, .65f, 1.55f);
        float volume = engine.Volume * (1f - .5f * engine.Gain);
        if (!current.Active) current.Queue(engine.Note, now + Lead, pitch);
        current.Read(now, pitch);
        if (!next.Active && current.Elapsed > 0)
        {
            float untilFade = (current.Remaining - current.Fade) / pitch;
            bool change = engine.Note != current.Note && current.Elapsed >= current.Fade;
            if (change || untilFade <= Lead + .06)
                next.Queue(engine.Note, now + Math.Max(.02, change ? Math.Min(Lead, untilFade) : untilFade), pitch);
        }

        float blend = 0;
        if (next.Active)
        {
            next.Read(now, pitch);
            blend = Math.Clamp(next.Elapsed / current.Fade, 0f, 1f);
            next.Mix(volume * blend);
        }
        current.Mix(volume * (1f - blend) * Math.Min(1f, current.Elapsed / current.Fade));
        if (blend >= 1f)
        {
            current.Stop();
            (current, next) = (next, current);
        }
    }

    internal void Stop()
    {
        current.Stop();
        next.Stop();
    }
}
