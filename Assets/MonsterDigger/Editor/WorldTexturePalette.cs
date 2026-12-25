using System;
using UnityEditor;
using UnityEngine;

namespace MonsterDigger.Editor
{
    internal sealed class WorldTexturePalette : AssetPostprocessor
    {
        private const string Art = "Assets/MonsterDigger/Art/";
        private const float Saturation = .82f;
        private const float Contrast = .80f;
        private const float Midpoint = 118f;
        private const float MidtoneLift = 12f;

        public override uint GetVersion() => 2;

        private void OnPostprocessTexture(Texture2D texture)
        {
            var importer = (TextureImporter)assetImporter;
            if (!importer.sRGBTexture ||
                (importer.textureType != TextureImporterType.Default && importer.textureType != TextureImporterType.Sprite) ||
                !IsSceneryColor(assetPath))
                return;

            // Work in the painted sRGB values before compression. Each reimport starts at the source.
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; ++i)
            {
                Color32 color = pixels[i];
                float luma = .2126f * color.r + .7152f * color.g + .0722f * color.b;
                // Lift the midtones without flattening the darkest and lightest paint.
                float tone = luma / 255f;
                float lift = 4f * MidtoneLift * tone * (1f - tone);
                pixels[i] = new Color32(Grade(color.r, luma, lift), Grade(color.g, luma, lift),
                    Grade(color.b, luma, lift), color.a);
            }
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true);
        }

        private static byte Grade(byte channel, float luma, float lift)
        {
            float muted = luma + (channel - luma) * Saturation;
            return (byte)Mathf.RoundToInt(Midpoint + (muted - Midpoint) * Contrast + lift);
        }

        private static bool IsSceneryColor(string path)
        {
            // The vendor textures below supply the bridge chains and treasure chests.
            if (path == "Assets/PickUp items pack/Materials/Chest_Wood.png" ||
                path == "Assets/Low poly medieval/MEDIEVAL_SERIES/POLYSTYLE_MEDIEVAL_VILLAGE/Astrofish_Common/C_Assets/C_Materials/PROTO_MedievalVillage_ColAtlas.tif")
                return true;

            if (!path.StartsWith(Art, StringComparison.Ordinal) || !path.EndsWith(".png", StringComparison.Ordinal))
                return false;

            string relative = path.Substring(Art.Length);
            if (relative.StartsWith("Cemetery/Ground/", StringComparison.Ordinal) ||
                relative.StartsWith("Cemetery/ClassicTombstone/", StringComparison.Ordinal))
                return true;

            if (relative.StartsWith("Cemetery/Props/", StringComparison.Ordinal))
                return relative.EndsWith("/BaseColor.png", StringComparison.Ordinal) &&
                    !relative.StartsWith("Cemetery/Props/skeleton-king-crown/", StringComparison.Ordinal) &&
                    !relative.StartsWith("Cemetery/Props/cemetery-ghost/", StringComparison.Ordinal) &&
                    !relative.StartsWith("Cemetery/Props/giant-grave-worm/", StringComparison.Ordinal);

            return relative switch
            {
                "Cemetery/Polish/GroundDetails.png" or
                "Cemetery/Polish/Mound1.png" or "Cemetery/Polish/Mound2.png" or
                "Cemetery/Polish/Mound3.png" or "Cemetery/Polish/Mound4.png" or
                "Cemetery/Zone02/GothicFootbridge.png" or "Cemetery/Zone02/RoyalMausoleumWalls.png" or
                "Cemetery/Zone02/RoyalOpenMausoleum.png" or "Cemetery/Zone02/RuinedMausoleum.png" or
                "Cemetery/Zone02/SkeletalWarriorStatue.png" or "Cemetery/Zone02/SkullBrazier.png" or
                "Egypt/01_sand.png" or "Egypt/02_compacted_sand_derived.png" or
                "Egypt/03_excavation_soil_derived.png" or "Egypt/Details.png" or
                "Egypt/Pharaoh Lid.png" or "Egypt/Temple surfaces.png" or
                "Forest/decorations.png" or "Forest/meadow.png" or "Forest/trail.png" or
                "Forest/understory.png" or "Forest/woodland-kit.png" or "Forest/woodland-volume.png" or
                "Swamp/StormFloor.png" or "Swamp/decorations.png" or "Swamp/mud.png" or
                "Swamp/overgrown-ground.png" or "Swamp/stone-and-timber.png" or "Swamp/wet-bank.png" or
                "Laboratory/Pavilion/BaseColor.png" or "Laboratory/ExperimentBed/BaseColor.png" or
                "Laboratory/TeslaCoil/BaseColor.png" or
                "Laboratory/RevivalControl/laboratory-revival-pedestal/BaseColor.png" or
                "Merchant/StallBaseColor.png" => true,
                _ => false
            };
        }
    }
}
