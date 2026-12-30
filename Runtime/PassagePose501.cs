using System.Collections.Generic;
using UnityEngine;

// A map uses the original source's tilt and applies its own yaw and dimensions.
// Keys identify authored placements, independent of the replacement donor.
internal static class PassagePose501
{
    static readonly Dictionary<(int Level, int Id), Vector3> UpInModel = new()
    {
        [(5, 69634)] = new Vector3(-0.16873269f, 0.5499958f, 0.817945f), // Bag_garbage_plastic_03
        [(43, 66629)] = new Vector3(0.03982359f, 0.07035518f, 0.99672675f), // bag_garbage_small
        // The donor is a wall lamp. Its emitting face lies in XY, facing +Z.
        // Under a canopy, +Z must point down before the final size fit.
        [(191, 58034)] = Vector3.back, // Lamp_SummerHotel_destroyable
        [(233, 67445)] = new Vector3(0f, 3.233552e-06f, -0.99999994f), // Toilet_paper_Pack_2
        [(233, 70915)] = new Vector3(0f, 1f, 0f), // Beer_Barrel
        [(243, 10356)] = new Vector3(0f, 0f, 1.0000002f), // supermarket_trolleyTrash
        [(253, 7415)] = new Vector3(-1f, 2.3022294e-06f, 2.9951334e-06f), // City_PostOffice_Paper1
        [(264, 31138)] = new Vector3(0.8007255f, -0.5990311f, 0f), // fire_extinguisher
        [(264, 34290)] = new Vector3(-0.06526319f, 0.083235115f, 0.99439055f), // Mannequin_var1_Men
        [(264, 36184)] = new Vector3(-0.9995694f, 0.009249531f, -0.027850151f), // Flowers_Dry_06
        [(264, 42849)] = new Vector3(0f, 0f, 1f), // kanistra_metall_update
        [(264, 43988)] = new Vector3(-0.19632041f, 0.12925392f, 0.97198325f), // Box_plastic_01
        [(312, 34877)] = new Vector3(0f, 0.022247612f, 0.9997525f), // Parking_Barrier_01
        [(312, 37058)] = new Vector3(0f, -0.002925127f, 0.9999958f), // Bus_stop_02
        [(335, 39549)] = new Vector3(-0.06470394f, 0.265934f, 0.9618174f), // garbadge_paper_bag_02
        [(410, 78857)] = new Vector3(0f, 0f, 1f), // Paper_cup_05
        [(415, 29657)] = new Vector3(0f, 1f, 0f), // plastic_bucket
        [(531, 5275)] = new Vector3(0.99989706f, 2.7120113e-06f, 0.0143513605f), // chair_old
    };

    internal static Quaternion For(string[] row, Quaternion donor)
    {
        if (!UpInModel.TryGetValue((int.Parse(row[0]), int.Parse(row[1])), out var up))
            return donor;
        // Spawn removes yaw and reapplies the authored heading.
        return Quaternion.FromToRotation(up.normalized, Vector3.up);
    }
}
