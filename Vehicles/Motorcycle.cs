using Bruhthrrr.Utils;
using ScheduleOne.DevUtilities;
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
        var bike = root.GetComponent<LandVehicle>();
        var source = FindSource(Constants.Source);
        var audio = root.GetComponentInChildren<VehicleSound>(true);
        audio.transform.localPosition = Vector3.zero;
        MotorcycleAudio.Prepare(audio, source);
        Core.Guard("Biker finishes", BikerFinish.Prepare);
        var model = Part(source.transform, Constants.Model);
        var seat = source.Seat.SittingPoint;
        var axle = Part(model, "Wheel_Front");
        var rear = Part(model, "Wheel_Rear");
        var wheels = root.GetComponentsInChildren<Wheel>(true);
        if (wheels.Length != 4 || !bike.Seats[0].isDriverSeat || !bike.Color || !bike.Rb ||
            !bike.intObj || !bike.boundingBox || !bike.vehicleModel || !seat || !Part(model, "Pivot"))
            throw new InvalidOperationException("Unexpected vehicle layout.");

        var parent = bike.vehicleModel.transform;
        foreach (var lod in root.GetComponentsInChildren<LODGroup>(true)) lod.enabled = false;
        foreach (var mesh in root.GetComponentsInChildren<Renderer>(true)) mesh.enabled = false;
        foreach (var mesh in root.GetComponentsInChildren<MeshCollider>(true)) mesh.enabled = false;
        foreach (var trunk in root.GetComponentsInChildren<StorageEntityInteractable>(true))
            trunk.gameObject.SetActive(false);
        // LoadingDock.SetOccupant always reads Storage.ItemSlots. Awake will build
        // an empty list on the clone, with no usable trunk or cargo to save.
        bike.Storage.SlotCount = 0;

        // Keep the donor wheel visuals hidden. Their transforms still drive
        // native suspension, skid detection and parked wheel collision.
        var visual = Object.Instantiate(model.gameObject, parent, false);
        visual.name = Constants.Model;
        visual.transform.rotation = root.transform.rotation;
        visual.transform.position = root.transform.TransformPoint(Vector3.up * Constants.Ground);
        visual.SetActive(true);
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
        bike.Color.BodyMeshes = new VehicleColor.BodyMesh[paint.Count];
        for (int i = 0; i < paint.Count; i++) bike.Color.BodyMeshes[i] = paint[i];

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
        body.center = new Vector3(0, .06f, -.04f);
        body.size = new Vector3(.54f, .85f, 2.32f);
        foreach (var pusher in root.GetComponentsInChildren<VehiclePusher>(true))
        {
            pusher.transform.localPosition = new Vector3(0, 0, Mathf.Sign(pusher.transform.localPosition.z) * 1.17f);
            pusher.GetComponent<BoxCollider>().size = new Vector3(.6f, .8f, .36f);
        }

        foreach (var wheel in wheels)
        {
            var offset = root.transform.InverseTransformPoint(wheel.transform.position);
            var hub = offset.z > 0 ? axle : rear;
            offset.z = model.InverseTransformPoint(hub.position).z;
            offset.x = Mathf.Sign(offset.x) * Constants.Track * .5f;
            wheel.transform.position = root.transform.TransformPoint(offset);
            wheel.DriftParticlesEnabled = false;
        }
        bike.centerOfMass.localPosition = new Vector3(0, -.42f, 0);
        bike.maxSteeringAngle = Constants.Steering;
        // A full turn takes 0.4 s from centre. The game and Chassis own steering after spawn.
        bike.steerRate = Constants.Steering / .4f;
        Core.Guard("Cheetah handling", () => ApplyHandling(bike));
        bike.reverseMultiplier = .32f;
        var camera = root.GetComponent<VehicleCamera>();
        camera.cameraOrigin.localPosition = new Vector3(0, .65f, .06f);
        camera.lateralOffset = 3.55f;
        camera.verticalOffset = 1.68f;
        FitLights(bike, visual.transform);
        Template = bike;
        Core.Trace($"Built {bike.VehicleCode} from {source.name}, {wheels.Length} contacts, {paint.Count} paint slots, seat {driver.transform.localPosition}");
    });

    private static void ApplyHandling(LandVehicle bike)
    {
        var cheetah = NetworkSingleton<VehicleManager>.Instance.GetVehiclePrefab("cheetah");
        if (!cheetah) throw new InvalidOperationException("Missing Cheetah prefab. Keeping donor handling.");

        // Match driving force per unit mass with the smaller wheels and lighter chassis.
        var tire = cheetah._driveWheels[0];
        // Both prefabs use a 0.5 m WheelCollider radius before transform scale.
        float radiusRatio = bike._driveWheels[0].transform.lossyScale.y / tire.transform.lossyScale.y;
        float torqueRatio = (bike.Rb.mass / cheetah.Rb.mass) * radiusRatio;
        var torque = new AnimationCurve(cheetah.motorTorque.keys);
        // LandVehicle also uses this curve in reverse. Taper the end instead of
        // letting the final nonzero Cheetah key apply indefinitely.
        torque.AddKey(Constants.TopSpeed + 8f, 0f);
        bike.motorTorque = torque;
        bike.diffGearing = cheetah.diffGearing * torqueRatio;
        bike.BrakeForceMultiplier = cheetah.BrakeForceMultiplier * radiusRatio;
        bike.handBrakeForce = cheetah.handBrakeForce * torqueRatio;
        bike.downforce = cheetah.downforce;
        foreach (var wheel in bike._driveWheels)
        {
            wheel._defaultData = tire._defaultData;
            wheel._rainOverrideData = tire._rainOverrideData;
        }
        Core.Log($"Chopper handling set from Cheetah, gearing={bike.diffGearing:F2}, top speed={bike.TopSpeed}.");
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
