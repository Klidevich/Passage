using System;
using EFT.Ballistics;
using UnityEngine;
using UnityEngine.AI;

// Shared countdown, inventory and player eligibility belong to the EFT exit.
// This component follows the result, including a departure without the payer.
internal sealed class PassazhRide : MonoBehaviour
{
    public PassazhRide(IntPtr pointer) : base(pointer) { }
    internal const float Wheelbase = 2.92f;
    const float Rear = 1.3343f, Straight = 6.6f, Radius = 5.34f;
    const float Bend = Radius * Mathf.PI * .5f;
    Vector3 startAxle;
    Quaternion startRotation;
    Action unsubscribe;
    PassazhVehicleWheels wheels;
    NavMeshObstacle obstacle;
    float distance, speed;
    bool bound, driving;

    public void Install(Texture2D lamps)
    {
        startRotation = transform.rotation;
        startAxle = transform.position - transform.right * Rear;
        Shell("Chassis", 0, .71f, 4.84f, .9f, 1.93f);
        Shell("Cabin", -.53f, 1.54f, 3.32f, .8f, 1.77f);
        obstacle = gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = new Vector3(4.96f, 2f, 2.04f);
        obstacle.center = Vector3.up;
        obstacle.carving = true;
        foreach (var renderer in GetComponentsInChildren<MeshRenderer>())
        foreach (var material in renderer.sharedMaterials)
        {
            if (material && material.name == "transit/LC_body_emissive" && lamps)
            {
                material.SetTexture("_VExEmission", lamps);
                // The preview shader adds the lens map directly to HDR
                // emission. Leave room for exposure and bloom in the raid.
                material.SetFloat("_VExPower", .34f);
                PassageClimate.Log.LogInfo("PASSAZH V-Ex Land Cruiser lights active");
            }
        }
        // The broad red spot behind the Dorms car complements the lit lenses.
        // Its parent moves with the chassis and is disabled along with the car.
        var glow = new GameObject("Tail light spill").AddComponent<Light>();
        glow.transform.SetParent(transform.Find("pose"), false);
        glow.transform.localPosition = new Vector3(.132f, 1.192f, -2.002f);
        glow.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -.2336f, -.9723f));
        glow.type = LightType.Spot;
        glow.color = new Color(1f, .112f, .072f);
        glow.intensity = .72f;
        glow.range = 2.75f;
        glow.spotAngle = 137.46f;
        glow.innerSpotAngle = 123.11f;
        glow.shadows = LightShadows.None;
        try { wheels = new PassazhVehicleWheels(transform); }
        catch (Exception ex) { PassageClimate.Log.LogWarning("V-Ex wheel setup: " + ex.Message); }
    }

    void Shell(string label, float x, float y, float length, float height, float width)
    {
        var part = new GameObject(label) { layer = LayerMask.NameToLayer("Terrain") };
        part.transform.SetParent(transform, false);
        part.transform.localPosition = new Vector3(x, y, 0);
        part.AddComponent<BoxCollider>().size = new Vector3(length, height, width);
        var metal = part.AddComponent<BallisticCollider>();
        metal._typeOfMaterial = MaterialType.MetalThin;
        metal.SurfaceSound = BaseBallistic.ESurfaceSound.MetalThin;
    }

    void Update()
    {
        if (!bound)
        {
            // The scene loads before the raid enables its selected extracts.
            if (!PassageClimate.Ready93) return;
            bound = true;
            var point = PassazhVehicleExit.Find(gameObject.scene);
            if (!point) PassageClimate.Log.LogWarning("V-Ex trigger not found");
            else PassageClimate.Log.LogInfo("PASSAZH V-Ex ready: " + point.Status);
            unsubscribe = PassazhVehicleExit.Subscribe(point, Depart, Hide);
            if (!driving) enabled = false;
            return;
        }
        if (!driving) return;
        float dt = Time.deltaTime;
        float target = distance < Straight + Bend ? 4.6f : 10.6f;
        float previous = speed;
        speed = Mathf.MoveTowards(speed, target, 2.15f * dt);
        distance += (previous + speed) * .5f * dt;

        // Follow the rear axle, not the centre of the model. The fixed gate
        // clears the entire car before steering onto the western cross street.
        float angle = Mathf.Clamp((distance - Straight) / Radius, 0, Mathf.PI * .5f);
        float forward = Mathf.Min(distance, Straight) + Mathf.Sin(angle) * Radius;
        float right = (1 - Mathf.Cos(angle)) * Radius + Mathf.Max(0, distance - Straight - Bend);
        Quaternion rotation = startRotation * Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
        Vector3 axle = startAxle + startRotation * new Vector3(forward, 0, -right);
        transform.SetPositionAndRotation(axle + rotation * Vector3.right * Rear, rotation);
        float steer = Mathf.Clamp01(Mathf.Min(distance - Straight, Straight + Bend - distance) + .43f);
        wheels?.Roll(distance, Mathf.Atan(Wheelbase / Radius) * Mathf.Rad2Deg * steer);
        if (distance > 51) Hide();
    }

    void Depart()
    {
        PassageClimate.Log.LogInfo("PASSAZH V-Ex departing");
        obstacle.enabled = false;
        driving = true;
        enabled = true;
    }
    void Hide()
    {
        PassageClimate.Log.LogInfo("PASSAZH V-Ex absent at " + distance.ToString("F1") + " m");
        gameObject.SetActive(false);
    }
    void OnDestroy()
    {
        unsubscribe?.Invoke();
    }
}
