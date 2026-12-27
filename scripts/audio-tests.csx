public static class AudioTests
{
    public static void Run()
    {
        foreach (int fps in new[] { 20, 60, 144 })
        {
            float dt = 1f / fps;
            var engine = new EngineEnvelope();
            var other = new EngineEnvelope();
            int starts = 0;
            for (int i = 0; i < 8 * fps; i++)
            {
                if (engine.Step(dt, true, true, 1, 0, false)) starts++;
                if (i == fps / 2 && engine.Gain < .9f) throw new Exception("Missing attack");
                if (i > 2 * fps && engine.Gain != 0) throw new Exception("Sustained burnout");
            }
            if (starts != 1 || other.Gain != 0) throw new Exception("Duplicated or shared rev");
            engine.Step(dt, true, true, 0, 0, false);
            if (!engine.Step(dt, true, true, 1, 1, false)) throw new Exception("Did not rearm");
            for (int i = 0; i < fps; i++) engine.Step(dt, false, true, 0, 0, false);
            if (engine.Gain != 0 || engine.Load != 0 || engine.Step(dt, true, true, 1, 0, false))
                throw new Exception("Dismount or cooldown");
            if (other.Step(dt, true, true, 0, 0, false) || other.Step(dt, true, true, 1, 0, true) ||
                other.Step(dt, true, true, -1, -3, false) || other.Step(dt, true, true, 1, 25, false))
                throw new Exception("Unwanted rev at idle, braking, reversing or cruising");
            var remote = new EngineEnvelope();
            starts = 0;
            for (int i = 0; i < fps; i++)
                if (remote.Step(dt, true, false, 0, 10 * dt * i, false)) starts++;
            if (starts != 1) throw new Exception("Remote acceleration");
        }
    }
}
