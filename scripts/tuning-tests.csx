#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bruhthrrr.Utils;
using ScheduleOne.Vehicles;
using ScheduleOne.Lighting;
using MarcosBodyshop.Api;
using UnityEngine;

// Minimal managed stand-ins for the public APIs. No game install required.
namespace ScheduleOne.Vehicles
{
    public class LandVehicle
    {
        public readonly Lamps lights = new();
        public bool IsPlayerOwned = true, IsSpawned = true, IsServer = true;
        public Guid GUID = Guid.NewGuid();
        public readonly PaintSlots Color = new();
        public LandVehicle NetworkObject => this;
        public int ObjectId = 42;
        public string VehicleCode = "";
        public static implicit operator bool(LandVehicle? v) => v != null;
    }
}

namespace ScheduleOne.Lighting
{
    public class VolumetricLightTracker
    {
        public bool Override, Enabled = true;
    }
}

namespace UnityEngine
{
    public static class Time { public static float unscaledTime; }
    public class Transform
    {
        public readonly MeshRenderer Lens = new();
        public Transform transform => this;
        public T GetComponent<T>() => (T)(object)Lens;
        public T[] GetComponentsInChildren<T>(bool all) => new[] { (T)(object)Lens };
    }
    public class Lamps
    {
        public bool HeadlightsOn = true;
        public Light[] headLightSources = { new Light() };
    }
    public class Light
    {
        public Color color = new(.5f, 1, 1, 1);
        public VolumetricLightTracker? Volume = new();
        public T GetComponent<T>() => typeof(T) == typeof(VolumetricLightTracker) ? (T)(object)Volume! : (T)(object)this;
        public static implicit operator bool(Light? value) => value != null;
    }
    public readonly record struct Color(float r, float g, float b, float a)
    {
        public static Color white => new(1,1,1,1);
        public float maxColorComponent => Math.Max(r, Math.Max(g, b));
    }
    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string text, out Color result)
        {
            result = text == "#FF8A2A" ? new Color(1, .54f, .16f, 1) : new Color(1, 0, 0, 1);
            return text == "#FF0000" || text == "#FF8A2A";
        }
    }
    public class MaterialPropertyBlock
    {
        public bool isEmpty = true;
        public Color Emission;
        public Material? Map;
        public void SetTexture(string key, Material texture)
        {
            if (key != "_BaseMap") throw new Exception("Wrong texture");
            Map = texture;
            isEmpty = false;
        }
        public float Intensity = 1f;
        public void SetFloat(string key, float value)
        {
            if (key is "_Metallic" or "_Smoothness") return;
            if (key != "_EmissionIntensity") throw new Exception("Unexpected lamp property");
            Intensity = value;
            isEmpty = false;
        }
        public void SetColor(string key, Color color)
        {
            isEmpty = false;
            if (key == "_EmissiveColor") Emission = color;
        }
    }
    public class Material
    {
        public string name = "";
        public Material GetTexture(string key) => this;
        public float GetFloat(string key) => 1;
        public Color GetColor(string name) => new(30, 20, 10, 0);
        public static implicit operator bool(Material? value) => value != null;
    }
    public class MeshRenderer
    {
        public string name = "Chopper_Handlebars01_LOD0";
        public Material[] sharedMaterials = { new(), new() { name = "Headlight_Round" } };
        public MaterialPropertyBlock? Block;
        public Material sharedMaterial => sharedMaterials[0];
        public static implicit operator bool(MeshRenderer? value) => value != null;
        public void GetPropertyBlock(MaterialPropertyBlock value, int slot)
        {
            value.isEmpty = Block == null;
            value.Map = Block?.Map;
            value.Intensity = Block?.Intensity ?? 1f;
            value.Emission = Block?.Emission ?? default;
        }
        public void SetPropertyBlock(MaterialPropertyBlock? value, int slot)
        {
            if (slot != 1) throw new Exception("Tinted the bars");
            Block = value;
        }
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
        public static string? Preview;
        public static string? ShownTuning(LandVehicle v, string key) => key == "xenon" ? Preview : null;
        public static TuningStats TuningStatsOf(LandVehicle v) =>
            v == Tuned ? new TuningStats { Steer = 1.15f, Gearing = 1.3f } : new TuningStats();
    }
}

namespace MarcosBodyshop.Api
{
    public sealed class BodyshopEntry
    {
        public string Id = "", Label = "";
        public int Price;
        public Func<LandVehicle, bool> Installed = null!;
        public Action<LandVehicle> Preview = null!, EndPreview = null!;
        public Func<LandVehicle, string?> Apply = null!;
    }

    public sealed class BodyshopCategory
    {
        public string Id = "", Label = "", Garage = "", Icon = "";
        public int Order = 200;
        public object? Camera, Locked;
        public Action<LandVehicle>? Left;
        public Func<LandVehicle, bool>? AppliesTo;
        public Func<LandVehicle, IEnumerable<BodyshopEntry>> Entries = null!;
    }

    public static class BodyshopApi
    {
        public static BodyshopCategory? Lights, Finishes;
        public static readonly BodyshopEntry[] Items = new[] {
            "xenon_stock", "xenon_blue", "neon_stock", "neon_red", "neonsides_lr",
            "rims_red", "tint_dark", "smoke_red", "unrelated"
        }.Select(id => new BodyshopEntry { Id = id }).ToArray();
        public static BodyshopCategory? Category(string id) => id == "looks"
            ? new BodyshopCategory { Entries = v => Items } : null;
        public static void RegisterCategory(BodyshopCategory category)
        {
            if (category.Id == "bruhthrrr_finishes") Finishes = category;
            else Lights = category;
        }
        public static readonly System.Collections.Generic.Dictionary<string, Func<LandVehicle, string?>> Rules = new();
        public static void Gate(string id, Func<LandVehicle, string?> rule) => Rules.Add(id, rule);
    }
}

namespace ScheduleOne.DevUtilities { public class OptimizedLight { } }

namespace Chassis.Tune
{
    internal static class Apply
    {
        internal class Car { internal LandVehicle V = new(); }
        private static void Step(Car c, string what, Action a) => a();
    }
}

namespace HarmonyLib
{
    public sealed class HarmonyMethod
    {
        public MethodInfo Prefix;
        public HarmonyMethod(Type type, string name) =>
            Prefix = type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!;
    }

    public sealed class Harmony
    {
        public delegate bool Hook(object car, string step, ref Action apply);
        public Hook? Prefix;
        public void Patch(MethodInfo original, HarmonyMethod prefix) =>
            Prefix = (Hook)prefix.Prefix.CreateDelegate(typeof(Hook));
    }
}

namespace Bruhthrrr
{
    static class Core
    {
        public static int Warnings;
        public static void Trace(string text) { }
        public static void Log(string text) { }
        public static void Warn(string context, Exception ex) => Warnings++;
        public static void Guard(string context, Action action)
        {
            try { action(); } catch (Exception ex) { Warn(context, ex); }
        }
    }

    public static class TuningTests
    {
        private static void CheckMenu(LandVehicle bike, LandVehicle car, bool xenon)
        {
            var lights = BodyshopApi.Lights!;
            var expected = BodyshopApi.Items.Take(5).Skip(xenon ? 0 : 2);
            if (lights.Id == "looks" || !lights.AppliesTo!(bike) || lights.AppliesTo(car) ||
                lights.Entries(car).Any() || !lights.Entries(bike).SequenceEqual(expected))
                throw new Exception("Lighting changed entries, exposed unsupported parts or affected cars");
        }

        private static void CheckStockLamp(LandVehicle bike)
        {
            var model = new Transform();
            var lamp = new Headlamp(bike, model);
            bike.lights.HeadlightsOn = false;
            lamp.Update();
            lamp.Update();
            if (model.Lens.Block is not { Intensity: 0 } || model.Lens.Block.Emission.maxColorComponent != 0)
                throw new Exception("Stock lens glowing on a parked bike without Chassis");
            bike.lights.HeadlightsOn = true;
            lamp.Update();
            if (model.Lens.Block != null) throw new Exception("Stock lens did not switch on");
            bike.lights.HeadlightsOn = false;
            lamp.Update();
            lamp.Restore();
            if (model.Lens.Block != null) throw new Exception("Dark lens survived teardown");
            bike.lights.HeadlightsOn = true;
        }

        private static void CheckXenon(LandVehicle bike, LandVehicle donor)
        {
            var mods = typeof(TuningTests).Assembly;
            var harmony = new HarmonyLib.Harmony();
            Xenon.Initialize(mods, "1.17.0", harmony);
            if (harmony.Prefix != null) throw new Exception("Hooked an upstream update");
            Xenon.Initialize(mods, "1.16.0", harmony);
            var car = new Chassis.Tune.Apply.Car { V = bike };
            void Step(Action callback)
            {
                if (harmony.Prefix!(car, "xenon", ref callback)) callback();
            }
            var model = new Transform();
            var lamp = new Headlamp(bike, model);
            var light = bike.lights.headLightSources[0];
            void Preview(string? value)
            {
                Chassis.Api.ChassisApi.Preview = value;
                Time.unscaledTime += .2f;
                lamp.Update();
            }
            Preview("FF0000");
            if (model.Lens.Block == null || light.color.r != .5f) throw new Exception("Overrode upstream beam");
            var volume = light.Volume!;
            Preview("FF8A2A");
            var glow = model.Lens.Block.Emission;
            if (glow.r != 4 || glow.g < 2 || glow.b >= 1 || !volume.Override || volume.Enabled)
                throw new Exception("Orange preview failed to limit glare");
            Preview(null);
            if (model.Lens.Block != null || volume.Override || !volume.Enabled)
                throw new Exception("Stock lens or volume not restored after changing preview");
            int calls = 0;
            Step(() => calls++);
            if (calls != 1 || Xenon.NeedsBeam) throw new Exception("Overrode a working renderer");
            try
            {
                Step(() => throw new MissingMethodException("other"));
                throw new Exception("Suppressed unrelated error");
            }
            catch (MissingMethodException) { }
            Step(() => throw new MissingMethodException("OptimizedLight.get__Light()"));
            Step(() => calls++);
            if (calls != 1 || !Xenon.NeedsBeam) throw new Exception("Xenon fallback did not take over");
            Preview("FF0000");
            if (light.color.r != 1 || model.Lens.Block == null) throw new Exception("Missing xenon preview");
            bike.lights.HeadlightsOn = false;
            lamp.Update(); // Same timestamp, before the next tuning poll.
            if (light.color.r != .5f || model.Lens.Block is not { Intensity: 0 } ||
                model.Lens.Block.Emission.maxColorComponent != 0 || volume.Override || !volume.Enabled)
                throw new Exception("Headlight switch ignored");
            volume.Override = true;
            volume.Enabled = false;
            bike.lights.HeadlightsOn = true;
            lamp.Update();
            if (light.color.r != 1 || model.Lens.Block is not { Intensity: 1, Emission.r: 4 })
                throw new Exception("Xenon did not light up again immediately");
            Preview(null);
            if (light.color.r != .5f || model.Lens.Block != null || !volume.Override || volume.Enabled)
                throw new Exception("Preview changed the existing volume override");
            light.Volume = null;
            Preview("FF8A2A");
            if (light.color.g != .54f) throw new Exception("Missing volume affected road light");
            lamp.Restore();
            if (light.color.r != .5f || model.Lens.Block != null) throw new Exception("Lamp teardown failed");
            car.V = donor;
            Step(() => calls++);
            if (calls != 2) throw new Exception("Affected a donor light");
        }

        private static void CheckSuspension()
        {
            static float Measure(float heightDifference)
            {
                var hubs = new SuspensionRoll();
                // Front and rear are at different heights during acceleration.
                float half = Constants.Track / 2;
                hubs.Add(half, -.2f);
                hubs.Add(-half, -.4f + heightDifference);
                hubs.Add(-half, -.2f + heightDifference);
                hubs.Add(half, -.4f);
                return hubs.Degrees;
            }

            float rise = Constants.Track * (float)Math.Tan(6 * Math.PI / 180);
            if (Math.Abs(Measure(0)) > .001 || Math.Abs(Measure(rise) - 6) > .001 ||
                Math.Abs(Measure(-rise) + 6) > .001 || Measure(1) != 12 || Measure(-1) != -12)
                throw new Exception("Hub roll sign, acceleration pitch cancellation or kerb limit");

            var partial = new SuspensionRoll();
            partial.Add(-.33f, .1f);
            partial.Add(-.33f, .1f);
            partial.Add(.33f, 0);
            partial.Add(.33f, float.NaN);
            if (partial.Degrees != 0) throw new Exception("Incomplete suspension should skip compensation");
            partial.Add(-.33f, 0);
            if (partial.Degrees != 0) throw new Exception("Unbalanced suspension should skip compensation");

            foreach (var side in new[] { -1, 1 })
            {
                var corner = new Cornering();
                corner.Step(1f / 60, 0, side, 0);
                for (int frame = 1; frame <= 120; frame++)
                {
                    corner.Step(1f / 60, frame * .2f, side, 15 * side);
                    float bank = corner.ModelLean(Measure(side * rise));
                    if (float.IsNaN(bank) || bank * side >= 0 || Math.Abs(bank) > 34)
                        throw new Exception("Invalid bank pulling away with steering held");
                }
            }
        }

        private static void CheckCornering()
        {
            if (Cornering.Lock(0, 1.3f, 1) != 36 || Cornering.Lock(60, 1, 1) != 16 ||
                Cornering.Lock(30, 1, 1) >= Cornering.Lock(30, 1, 1.3f))
                throw new Exception("Steering limits or gearing changed");
            if (Cornering.Lock(20, 1.3f, 1.3f) != 36 || Cornering.Lock(60, 1.3f, 1.3f) != 16 ||
                Cornering.Lock(78, 1.3f, 1.3f) != 16 || Cornering.Lock(40, 1.3f, 1.3f) >= 28)
                throw new Exception("Tuned lock did not taper with road speed");
            if (Cornering.DriverInput(-1, 9) != 0 || Cornering.DriverInput(-1, .5f) != -1 ||
                Cornering.RemoteInput(-3, 16) != 0 || Cornering.RemoteInput(16, 16) != 1)
                throw new Exception("Wheel reversal or replicated steering dead zone");
            foreach (int fps in new[] { 20, 60, 144 })
            {
                var turn = new Cornering();
                void Hold(float seconds, float speed, float input)
                {
                    for (int i = 0; i < seconds * fps; i++)
                        turn.Step(1f / fps, speed, input, 45 * input);
                }
                Hold(1, 0, 1);
                if (turn.Lean != 0) throw new Exception("Leaned at rest");
                Hold(2, 20, 1);
                if (Math.Abs(turn.Lean + 16) > .01) throw new Exception("City-speed lean");
                Hold(2, 0, 0);
                Hold(.4f, 40, 1);
                if (turn.Lean > -26 || turn.Lean <= -28) throw new Exception("Lean entry timing");
                Hold(4, 40, 1);
                if (Math.Abs(turn.Lean + 28) > .01) throw new Exception("Stopped leaning during turn");
                Hold(.1f, 40, 0);
                if (turn.Lean > -12) throw new Exception("Snapped upright");
                Hold(1, 70, -1);
                if (turn.Lean < 33.9 || turn.Lean > 34) throw new Exception("Reversal or lean limit");
                Hold(2, 0, -1);
                if (turn.Lean != 0) throw new Exception("Did not recover at stop");
                Hold(1, -20, 1);
                if (Math.Abs(turn.Lean) > 3.01) throw new Exception("Excess reverse lean");

                foreach (int side in new[] { -1, 1 })
                foreach (int ms in new[] { 0, 50, 100, 133, 150, 200 })
                {
                    Hold(2, 60, side);
                    float roll = -12 * side;
                    if (Math.Abs(turn.ModelLean(roll) + roll - turn.Lean) > .01)
                        throw new Exception("Body roll compounded visual lean");
                    for (int i = 0; i < Math.Round(ms * fps / 1000.0); i++)
                        turn.Step(1f / fps, 60, -side, 0);
                    Recover();
                    Hold(1f / fps, 60, side);
                    Recover();
                }

                void Recover()
                {
                    for (int i = 0; i < 2 * fps; i++)
                    {
                        float before = turn.Lean;
                        turn.Step(1f / fps, 60, 0, 45);
                        if (turn.Lean * before < 0 || Math.Abs(turn.Lean) > Math.Abs(before))
                            throw new Exception($"Overshoot at {fps} FPS: {before} to {turn.Lean}");
                    }
                    if (turn.Lean != 0 || turn.ModelLean(10) != 0)
                        throw new Exception("Residual lean after correction");
                }
            }
        }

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
            CheckStockLamp(bike);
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

            CheckMenu(bike, donor, false);
            Tuning.Initialize(mods, mods, true);
            CheckMenu(bike, donor, true);
            CheckXenon(bike, donor);
            CheckSuspension();
            CheckCornering();
            FinishTests.Run(bike, donor);
            foreach (string id in new[] { "stance", "hydraulics", "suspension", "trunk", "looks", "booster" })
                if (rules[id](bike) != "" || rules[id](donor) != null)
                    throw new Exception("Wrong vehicle filter for " + id);
            if (rules.Count != 6 || Core.Warnings != 1) throw new Exception("Unexpected shop restrictions");
            Chassis.Api.ChassisApi.Tuned = null;
            Check(bike, 1, 1);
        }
    }
}
