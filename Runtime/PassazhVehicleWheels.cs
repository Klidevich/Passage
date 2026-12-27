using System;
using UnityEngine;

// The Customs extraction car supplies four distinct wheel transforms.
// Pivot only the local instances. The shared LOD meshes remain untouched.
internal sealed class PassazhVehicleWheels
{
    const float Radius = .4298f;
    readonly Transform[] hubs = new Transform[4];
    readonly float[] spin = new float[4];
    float previous;

    public PassazhVehicleWheels(Transform vehicle)
    {
        int count = 0;
        foreach (var filter in vehicle.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (!mesh || mesh.name != "model_Wheel_L_LOD0") continue;
            var centre = vehicle.InverseTransformPoint(filter.transform.TransformPoint(mesh.bounds.center));
            int i = (centre.x > 0 ? 0 : 2) + (centre.z < 0 ? 0 : 1);
            if (hubs[i]) throw new InvalidOperationException("V-Ex wheel overlap");
            var hub = hubs[i] = new GameObject("Hub " + i).transform;
            hub.SetParent(vehicle, false);
            hub.localPosition = centre;
            filter.transform.SetParent(hub, true);
            count++;
        }
        Debug.Log("PASSAZH V-Ex wheels=" + count);
    }

    public void Roll(float metres, float steeringDegrees)
    {
        float travel = metres - previous;
        previous = metres;
        float turn = Mathf.Tan(steeringDegrees * Mathf.Deg2Rad);
        for (int i = 0; i < hubs.Length; i++)
        {
            var hub = hubs[i];
            if (!hub) continue;
            // Relative travel of each tyre around the rear axle's bend.
            // In this frame +X leads, and -Z is the inside of a right turn.
            float longitudinal = 1 + hub.localPosition.z * turn / PassazhRide.Wheelbase;
            float lateral = i < 2 ? turn : 0;
            float yaw = Mathf.Atan2(lateral, longitudinal) * Mathf.Rad2Deg;
            float stride = Mathf.Sqrt(longitudinal * longitudinal + lateral * lateral);
            spin[i] = (spin[i] - travel * stride / Radius * Mathf.Rad2Deg) % 360f;
            hub.localRotation = Quaternion.AngleAxis(yaw, Vector3.up)
                              * Quaternion.AngleAxis(spin[i], Vector3.forward);
        }
    }
}
