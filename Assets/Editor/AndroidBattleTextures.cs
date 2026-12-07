using System;
using UnityEditor;

namespace AstralGuardians.Editor
{
    internal sealed class AndroidBattleTextures : AssetPostprocessor
    {
        private const string BattleResources = "Assets/Resources/Battle/";
        private static readonly string[] Battlefields =
        {
            "Forest.jpg", "Swamp.jpg", "Oasis.jpg", "Tundra.jpg", "Crater.jpg",
            "Reef.jpg", "Cavern.jpg", "SkyGarden.jpg", "SanctumScene.jpg", "Citadel.jpg"
        };

        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(BattleResources, StringComparison.Ordinal)) return;

            string artwork = assetPath.Substring(BattleResources.Length);
            var importer = (TextureImporter)assetImporter;
            var android = importer.GetPlatformTextureSettings("Android");
            android.name = "Android";
            android.overridden = true;
            android.format = FormatFor(artwork);
            android.compressionQuality = 100;
            android.crunchedCompression = false;
            importer.SetPlatformTextureSettings(android);
        }

        private static TextureImporterFormat FormatFor(string artwork)
        {
            // Keep finer blocks for character and UI edges than for painted ground.
            if (artwork.StartsWith("StageScenes/", StringComparison.Ordinal) || Array.IndexOf(Battlefields, artwork) >= 0)
                return TextureImporterFormat.ASTC_8x8;
            if (artwork.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                artwork.StartsWith("Terrain/", StringComparison.Ordinal))
                return TextureImporterFormat.ASTC_6x6;
            return TextureImporterFormat.ASTC_5x5;
        }
    }
}
