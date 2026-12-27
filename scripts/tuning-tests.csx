// Minimal managed stand-ins for the public APIs. No game install required.
namespace ScheduleOne.Vehicles
{
    public class LandVehicle
    {
        public string VehicleCode = "";
        public static implicit operator bool(LandVehicle? v) => v != null;
    }
}

namespace Chassis.Api
{
    public sealed class TuningStats
    {
        public float Steer = 1f, Gearing = 1f;
    }

    public static class ChassisApi
    {
        public static LandVehicle? Tuned;
        public static TuningStats TuningStatsOf(LandVehicle v) =>
            v == Tuned ? new TuningStats { Steer = 1.15f, Gearing = 1.3f } : new TuningStats();
    }
}

namespace MarcosBodyshop.Api
{
    public static class BodyshopApi
    {
        public static readonly System.Collections.Generic.Dictionary<string, Func<LandVehicle, string?>> Rules = new();
        public static void Gate(string id, Func<LandVehicle, string?> rule) => Rules.Add(id, rule);
    }
}

namespace Bruhthrrr.Utils
{
    static class Constants { public const string Code = "test_chopper"; }
}

namespace Bruhthrrr
{
    static class Core
    {
        public static int Warnings;
        public static void Log(string text) { }
        public static void Warn(string context, Exception ex) => Warnings++;
        public static void Guard(string context, Action action)
        {
            try { action(); } catch (Exception ex) { Warn(context, ex); }
        }
    }

    public static class TuningTests
    {
        public static void Run()
        {
            var mods = typeof(TuningTests).Assembly;
            var rules = MarcosBodyshop.Api.BodyshopApi.Rules;
            var bike = new LandVehicle { VehicleCode = Constants.Code };
            var other = new LandVehicle { VehicleCode = Constants.Code };
            var donor = new LandVehicle { VehicleCode = "shitbox" };
            void Check(LandVehicle v, float turn, float ratio)
            {
                Tuning.Read(v, out var s, out var g);
                if (s != turn || g != ratio) throw new Exception("Wrong tuning factors");
            }

            Tuning.Initialize(null, null);
            Check(bike, 1, 1);
            if (Tuning.Enabled || Core.Warnings != 0) throw new Exception("Missing mods must be optional");

            Tuning.Initialize(typeof(string).Assembly, mods);
            if (Tuning.Enabled || Core.Warnings != 1 || rules["steering"](bike) != "")
                throw new Exception("Incompatible Chassis did not fall back safely");
            rules.Clear();

            Chassis.Api.ChassisApi.Tuned = bike;
            Tuning.Initialize(mods, null);
            Check(bike, 1.15f, 1.3f);
            Check(other, 1, 1);
            if (rules.Count != 0) throw new Exception("Shop rules without the shop");

            Tuning.Initialize(mods, mods);
            foreach (string id in new[] { "stance", "hydraulics", "suspension", "trunk", "looks", "booster" })
                if (rules[id](bike) != "" || rules[id](donor) != null)
                    throw new Exception("Wrong vehicle filter for " + id);
            if (rules.Count != 6 || Core.Warnings != 1) throw new Exception("Unexpected shop restrictions");
            Chassis.Api.ChassisApi.Tuned = null;
            Check(bike, 1, 1);
        }
    }
}
