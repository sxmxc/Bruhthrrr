public static class AudioTests
{
    public static void Run()
    {
        foreach (int fps in new[] { 20, 60, 144 })
        {
            float dt = 1f / fps;
            // Check the slower startup and moving rev against the recorded squeal.
            foreach (float throttle in new[] { 0f, 1f })
            {
                var crop = new EngineEnvelope();
                crop.Step(dt, true, true, 0, 0, false);
                if (throttle > 0)
                {
                    for (int i = 0; i < fps; i++) crop.Step(dt, true, true, 0, 60, false);
                    if (crop.Step(dt, true, true, 1, 60, false) != Rev.Throttle)
                        throw new Exception("Missing high speed rev");
                }
                for (int i = 1; i <= fps; i++)
                {
                    crop.Step(dt, true, true, throttle, 60, false);
                    if (i == (int)((EngineEnvelope.Duration - .12f) * fps) && (crop.Gain <= 0 || crop.Gain >= 1))
                        throw new Exception("Missing fade before tire squeal");
                    if (i * dt * EngineEnvelope.RevPitch >= .9f && crop.Gain > 0)
                        throw new Exception($"Tire squeal audible at {fps} fps");
                }
            }

            var engine = new EngineEnvelope();
            var other = new EngineEnvelope();
            Rev Drive(float throttle, float speed = 0, bool brake = false) =>
                engine.Step(dt, true, true, throttle, speed, brake);

            if (Drive(0) != Rev.Startup) throw new Exception("Missing startup");
            for (int i = 0; i < 2 * fps; i++)
            {
                if (Drive(0) != Rev.None) throw new Exception("Repeating startup");
                if (i == fps / 2 && engine.Gain < .9f) throw new Exception("Quiet startup");
            }
            if (engine.Gain != 0 || other.Gain != 0) throw new Exception("Idle or shared rev");

            // Give a single-frame tap time to fade the old source and start the next one.
            void Tap(float throttle, float speed)
            {
                int starts = Drive(throttle, speed) == Rev.Throttle ? 1 : 0;
                for (int i = 0; i < fps / 3; i++)
                    if (Drive(0, speed) == Rev.Throttle) starts++;
                if (starts != 1 || engine.Gain < .9f) throw new Exception($"Missed tap at {speed}, {fps} fps");
            }

            Tap(.15f, 0);
            Tap(1, 25);
            Tap(.5f, 40);
            for (int i = 0; i < fps; i++) Drive(0, 35);
            if (engine.Gain != 0) throw new Exception("Tap failed to fade");
            if (Drive(1, 25, true) != Rev.None || Drive(-1, -3) != Rev.None ||
                Drive(.04f) != Rev.None) throw new Exception("Brake, reverse or stick drift");

            if (Drive(1) != Rev.Throttle) throw new Exception("Missing pull away");
            for (int i = 0; i < 5 * fps; i++)
                if (Drive(1) != Rev.None) throw new Exception("Held throttle retriggered");
            if (engine.Gain != 0) throw new Exception("Sustained burnout");
            engine.Step(dt, false, false, 0, 0, false);
            if (Drive(0) != Rev.Startup) throw new Exception("Remount after long ride");
            Tap(1, 2);
            Drive(1, 5);
            for (int i = 0; i < fps; i++)
                if (engine.Step(dt, false, false, 0, 0, false) != Rev.None)
                    throw new Exception("Pending rev after exit");
            if (!engine.Resting || Drive(1) != Rev.Startup) throw new Exception("Dismount or restart");
            if (Drive(1) != Rev.None) throw new Exception("Double start");

            var remote = new EngineEnvelope();
            if (remote.Step(dt, true, false, 0, 20, false) != Rev.Startup) throw new Exception("Remote mount");
            for (int i = 0; i < 3 * fps; i++)
                if (remote.Step(dt, true, false, 0, 20, false) != Rev.None) throw new Exception("Remote cruise");
            int pulls = 0;
            for (int i = 0; i < fps; i++)
                if (remote.Step(dt, true, false, 0, 20 + 10 * dt * i, false) == Rev.Throttle) pulls++;
            if (pulls != 1) throw new Exception("Remote acceleration");
        }
    }
}
