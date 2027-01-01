using Bruhthrrr.Utils;
using ScheduleOne.Storage;
using ScheduleOne.Vehicles;
using ScheduleOne.Vehicles.Sound;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Bruhthrrr;

internal static class Motorcycle
{
    internal static LandVehicle? Template { get; private set; }

    // S1API invokes this once on the inactive, persistent donor. Never clone a
    // Motorbike root (it would bring its own NetworkObject and camp behaviour).
    internal static void Build(GameObject root) => Core.Guard("Chopper construction", () =>
    {
        // S1API retains the donor even if OnBuild fails. Check its dependencies
        // before hiding the car, moving the seat or changing any colliders.
        Template = null;
        var bike = root.GetComponent<LandVehicle>();
        var source = FindSource(Constants.Source);
        var model = Part(source.transform, Constants.Model);
        var seat = source.Seat.SittingPoint;
        Part(model, "Pivot");
        Part(model, "Wheel_Front");
        Part(model, "Wheel_Rear");
        var camera = root.GetComponent<VehicleCamera>();
        var wheels = root.GetComponentsInChildren<Wheel>(true);
        var pushers = root.GetComponentsInChildren<VehiclePusher>(true);
        if (!seat || !bike || !bike.Rb || !bike.vehicleModel || !bike.Color || !bike.Storage ||
            !bike.intObj || !bike.boundingBox || !bike.NavMeshObstacle || bike.motorTorque == null ||
            !camera || !camera.cameraOrigin || wheels.Length != 4 ||
            bike.Seats.Length == 0 || !bike.Seats[0] || !bike.Seats[0].isDriverSeat || bike.exitPoints.Count == 0)
            throw new InvalidOperationException("Unexpected vehicle layout.");
        if (!bike.lights || bike.lights.headLightSources.Length == 0 || !bike.lights.headLightSources[0] ||
            bike.lights.brakeLightSources.Length == 0 || !bike.lights.brakeLightSources[0])
            throw new InvalidOperationException("Missing vehicle lights.");
        foreach (var wheel in wheels)
            if (!wheel.staticCollider) throw new InvalidOperationException("Missing parked wheel collider.");
        foreach (var pusher in pushers)
            if (!pusher.GetComponent<BoxCollider>()) throw new InvalidOperationException("Missing pusher collider.");
        for (int i = 0; i < bike.exitPoints.Count; i++)
            if (!bike.exitPoints[i]) throw new InvalidOperationException("Missing vehicle exit.");

        var lods = root.GetComponentsInChildren<LODGroup>(true);
        var meshes = root.GetComponentsInChildren<Renderer>(true);
        var audio = root.GetComponentInChildren<VehicleSound>(true);
        var visual = Object.Instantiate(model.gameObject, bike.vehicleModel.transform, false);
        visual.SetActive(false);
        visual.name = Constants.Model;
        visual.transform.rotation = root.transform.rotation;
        visual.transform.position = root.transform.TransformPoint(Vector3.up * Constants.Ground);
        var paint = new List<VehicleColor.BodyMesh>();
        foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
        {
            renderer.gameObject.layer = root.layer;
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] && mats[i].name.StartsWith("Chopper_Paint", StringComparison.Ordinal))
                    paint.Add(new VehicleColor.BodyMesh { Renderer = renderer, MaterialIndex = i });
        }
        if (paint.Count == 0) throw new InvalidOperationException("Chopper paint slots missing.");
        MotorcycleAudio.Prepare(audio, source);
        audio.transform.localPosition = Vector3.zero;
        Core.Guard("Biker finishes", BikerFinish.Prepare);
        foreach (var lod in lods) lod.enabled = false;
        foreach (var mesh in meshes) mesh.enabled = false;
        foreach (var trunk in root.GetComponentsInChildren<StorageEntityInteractable>(true))
            trunk.gameObject.SetActive(false);
        // LoadingDock.SetOccupant always reads Storage.ItemSlots. Awake will build
        // an empty list on the clone, with no usable trunk or cargo to save.
        bike.Storage.SlotCount = 0;
        bike.Color.BodyMeshes = new VehicleColor.BodyMesh[paint.Count];
        for (int i = 0; i < paint.Count; i++) bike.Color.BodyMeshes[i] = paint[i];

        // The model and seat tilt together, independently of the road wheels.
        var driver = bike.Seats[0];
        bike.Seats = [driver];
        driver.transform.SetParent(visual.transform, false);
        driver.transform.localPosition = model.InverseTransformPoint(seat.position);
        driver.transform.localRotation = Quaternion.identity;
        for (int i = 0; i < bike.exitPoints.Count; i++)
        {
            var exit = bike.exitPoints[i];
            exit.localPosition = new Vector3(Mathf.Sign(exit.localPosition.x) * .96f, 0, 0);
        }
        bike.intObj.transform.localPosition = new Vector3(0, .19f, 0);
        bike.intObj.transform.localScale = new Vector3(.86f, .9f, 1.75f);
        bike.boundingBox.transform.localPosition = new Vector3(0, .15f, 0);
        bike.boundingBox.transform.localScale = new Vector3(.89f, 1.55f, 2.7f);
        bike.NavMeshObstacle.size = new Vector3(.86f, 1.4f, 2.65f);
        var body = root.AddComponent<BoxCollider>();
        body.enabled = false;
        body.center = new Vector3(0, .06f, -.04f);
        body.size = new Vector3(.54f, .85f, 2.32f);
        foreach (var pusher in pushers)
        {
            pusher.transform.localPosition = new Vector3(0, 0, Mathf.Sign(pusher.transform.localPosition.z) * 1.17f);
            pusher.GetComponent<BoxCollider>().size = new Vector3(.6f, .8f, .36f);
        }

        foreach (var wheel in wheels)
        {
            wheel.DriftParticlesEnabled = false;
            // The game enables these car-sized meshes when parked.
            wheel.staticCollider.isTrigger = true;
        }

        // The Cheetah still delivers torque past its last key, even in reverse.
        // Keep the Chopper's existing cutoff on its own copy of the curve.
        var torque = new AnimationCurve(bike.motorTorque.keys);
        torque.AddKey(Constants.TopSpeed + 8f, 0f);
        bike.motorTorque = torque;
        bike.reverseMultiplier = .32f;

        camera.cameraOrigin.localPosition = new Vector3(0, .65f, .06f);
        camera.lateralOffset = 3.55f;
        camera.verticalOffset = 1.68f;
        FitLights(bike, visual.transform);
        visual.SetActive(true);
        Template = bike;
        Core.Trace($"Built {bike.VehicleCode} from {source.name}, {wheels.Length} contacts, {paint.Count} paint slots, seat {driver.transform.localPosition}");
    });

    // A freshly loaded kinematic body still reports Unity's default inertia (1,1,1).
    // Let Unity calculate the complete donor's inertia before changing its colliders.
    internal static void FitBody(Rigidbody rb, GameObject shell)
    {
        bool parked = rb.isKinematic;
        try
        {
            if (parked) rb.isKinematic = false;
            var inertia = rb.inertiaTensor;
            var axes = rb.inertiaTensorRotation;
            foreach (var mesh in shell.GetComponentsInChildren<MeshCollider>(true))
                if (!mesh.isTrigger) mesh.enabled = false;
            rb.GetComponent<BoxCollider>().enabled = true;
            rb.inertiaTensor = inertia;
            rb.inertiaTensorRotation = axes;
        }
        finally
        {
            // Restore the game's simulation state before the next physics step.
            if (parked) rb.isKinematic = true;
        }
    }

    internal static Motorbike FindSource(string name)
    {
        var network = FishNet.InstanceFinder.NetworkManager;
        if (network && network.SpawnablePrefabs != null)
        {
            var prefabs = network.SpawnablePrefabs;
            int count = prefabs.GetObjectCount();
            for (int i = 0; i < count; i++)
            {
                var prefab = prefabs.GetObject(true, i);
                if (prefab && prefab.name == name && !prefab.gameObject.scene.IsValid())
                    return prefab.GetComponent<Motorbike>();
            }
        }
        foreach (var prop in Resources.FindObjectsOfTypeAll<Motorbike>())
            if (prop.name == name && !prop.gameObject.scene.IsValid()) return prop;
        throw new InvalidOperationException($"Native {name} prefab unavailable.");
    }

    internal static Transform Part(Transform root, string name)
    {
        foreach (var part in root.GetComponentsInChildren<Transform>(true))
            if (part.name == name) return part;
        throw new InvalidOperationException($"Missing {name} under {root.name}");
    }

    private static void FitLights(LandVehicle bike, Transform model)
    {
        foreach (var light in bike.GetComponentsInChildren<Light>(true)) light.gameObject.SetActive(false);
        var head = bike.lights.headLightSources[0];
        head.transform.SetParent(model, false);
        head.transform.localPosition = new Vector3(0, .96f, .68f);
        head.transform.localRotation = Quaternion.identity;
        head.transform.localScale = Vector3.one;
        head.gameObject.SetActive(true);
        bike.lights.headLightSources = [head];
        var brake = bike.lights.brakeLightSources[0];
        brake.transform.SetParent(model, false);
        brake.transform.localPosition = new Vector3(0, .79f, -1.15f);
        brake.gameObject.SetActive(true);
        bike.lights.brakeLightSources = [brake];
    }
}
