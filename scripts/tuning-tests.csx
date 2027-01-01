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
    public static class ChassisApi
    {
        public static string? Preview;
        public static string? ShownTuning(LandVehicle v, string key) => key == "xenon" ? Preview : null;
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
        public Action<LandVehicle>? Entered, Left;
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
        public static int Visits;
        public static BodyshopCategory? Category(string id) => id == "looks"
            ? new BodyshopCategory { Entries = v => Items, Entered = v => Visits++, Left = v => Visits-- } : null;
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
            lights.Entered!(bike);
            if (BodyshopApi.Visits != 1) throw new Exception("Missing category entry");
            lights.Left!(bike);
            if (BodyshopApi.Visits != 0) throw new Exception("Missing category cleanup");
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

        private static void CheckCornering()
        {
            foreach (int fps in new[] { 20, 60, 144 })
            foreach (int side in new[] { -1, 1 })
            {
                var corner = new Cornering();
                void Ride(float axis, int frames, bool keyboard = true)
                {
                    for (int i = 0; i < frames; i++)
                    {
                        corner.Update(side * axis, keyboard, 1f / fps);
                        if (Math.Sign(corner.Lean) != -Math.Sign(corner.Bars))
                            throw new Exception("Rider and bars disagree");
                    }
                }

                Ride(.7071f, fps); // W+A or W+D
                if (-side * corner.Lean != 34) throw new Exception("Missing visual lean");
                Ride(1, 1);
                if (-side * corner.Lean != 34) throw new Exception("Releasing W changed a held turn");

                // Check the transition itself, including another reversal before settling.
                int tenth = (int)Math.Ceiling(fps * .1);
                Ride(-1, tenth);
                if (side * corner.Lean < 16.9f) throw new Exception("Late turn reversal");
                Ride(.7071f, tenth);
                if (-side * corner.Lean < 16.9f) throw new Exception("Late second reversal");
                for (int i = 0; i < fps; i++)
                {
                    float before = corner.Lean;
                    Ride(0, 1);
                    if (side * corner.Lean > 0 || Math.Abs(corner.Lean) > Math.Abs(before))
                        throw new Exception("Overshoot on release");
                }
                if (corner.Lean != 0 || corner.Bars != 0) throw new Exception("Residual turn");
                Ride(.5f, fps, false);
                if (-side * corner.Lean != 17) throw new Exception("Partial controller lean");
                Ride(-.5f, tenth, false);
                if (side * corner.Lean < 8.4f) throw new Exception("Late stick reversal");
            }
        }

        public static void Run()
        {
            var mods = typeof(TuningTests).Assembly;
            var rules = MarcosBodyshop.Api.BodyshopApi.Rules;
            var bike = new LandVehicle { VehicleCode = Constants.Code };
            var donor = new LandVehicle { VehicleCode = "shitbox" };
            CheckStockLamp(bike);
            Bodyshop.Register(mods, false);
            CheckMenu(bike, donor, false);
            rules.Clear();
            Bodyshop.Register(mods, true);
            CheckMenu(bike, donor, true);
            CheckXenon(bike, donor);
            CheckCornering();
            FinishTests.Run(bike, donor);
            foreach (string id in new[] { "stance", "hydraulics", "suspension", "trunk", "looks", "booster" })
                if (rules[id](bike) != "" || rules[id](donor) != null)
                    throw new Exception("Wrong vehicle filter for " + id);
            if (rules.Count != 6 || Core.Warnings != 0) throw new Exception("Unexpected shop restrictions");
        }
    }
}
