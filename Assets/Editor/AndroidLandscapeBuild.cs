using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AstralGuardians.Editor
{
    internal sealed class AndroidLandscapeBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;

        [InitializeOnLoadMethod]
        private static void ApplyAndroidIdentityOnLoad()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
                ApplyIdentity();
        }

        private static void ApplyIdentity()
        {
            PlayerSettings.productName = "Astral Guardians";
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.show = false;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Branding/LauncherIcon.png");
            if (icon == null)
                throw new BuildFailedException("Astral Guardians launcher icon could not be imported.");

            if (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Battle/LaunchArt.jpg") == null)
                throw new BuildFailedException("Astral Guardians launch artwork could not be imported.");

            ApplyIdentity();

            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (PlatformIcon slot in slots)
                {
                    slot.layerCount = Mathf.Max(1, slot.minLayerCount);
                    for (int layer = 0; layer < slot.layerCount; layer++)
                        slot.SetTexture(icon, layer);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
            }

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }
    }
}
