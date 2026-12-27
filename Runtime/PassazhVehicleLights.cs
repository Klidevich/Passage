using System;
using System.IO;
using TarkovSDK.Editor;
using UnityEngine;

internal static partial class LocalLibrary
{
    sealed partial class LocalSet09
    {
        Texture2D extractionLamps;

        // The SDK preview imports albedo, normal and specular maps. Resolve
        // the additional lamp texture from this car in the player's scene.
        void LoadExtractionLamps(GameFiles files, GameSceneTree tree, GameSceneTree.Node car)
        {
            if (extractionLamps) return;
            try
            {
                foreach (var part in tree.Subtree(car))
                {
                    if (part.Materials == null || part.Name != "model_Toyota_LOD0") continue;
                    foreach (var slot in part.Materials)
                    {
                        if (!files.Resolve(tree.File, slot, out var file, out var info)) continue;
                        var material = file.Read(info.PathId, "m_Name", "m_SavedProperties");
                        if (material.Str("m_Name") != "LC_body_emissive") continue;
                        foreach (var entry in material.Obj("m_SavedProperties").Map("m_TexEnvs"))
                        {
                            if (entry.Key as string != "_EmissionMap") continue;
                            var tex = ((GameValue)entry.Value).Ref("m_Texture");
                            var raw = GameModelReader.Texture(files, file, tex, 1024, out var error);
                            if (raw == null) throw new IOException(error);
                            var map = Temp(new Texture2D(raw.Width, raw.Height, (TextureFormat)raw.Format, raw.Mips, false));
                            map.name = "V-Ex optics";
                            map.LoadRawTextureData(raw.Data);
                            map.Apply(false, true);
                            map.filterMode = FilterMode.Trilinear;
                            extractionLamps = map;
                            return;
                        }
                    }
                }
                throw new IOException("missing LC_body_emissive or _EmissionMap");
            }
            catch (Exception ex) { PassageClimate.Log.LogWarning("V-Ex lights: " + ex.Message); }
        }
    }
}
