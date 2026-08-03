using UnityEditor;
using UnityEngine;

namespace BhopGame.EditorTools
{
    [InitializeOnLoad]
    public static class StrafeProtocolBranding
    {
        private const string IconPath = "Assets/Branding/strafe_protocol_icon.png";

        static StrafeProtocolBranding()
        {
            EditorApplication.delayCall += ApplyBranding;
        }

        [MenuItem("BHOP PROTOCOL/Apply Branding")]
        public static void ApplyBranding()
        {
            PlayerSettings.companyName = "Furkan Enes";
            PlayerSettings.productName = "BHOP PROTOCOL";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(
                UnityEditor.Build.NamedBuildTarget.Standalone,
                "com.furkanenes.bhopprotocol");

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) return;

#pragma warning disable 0618
            int[] iconSizes = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Standalone);
            Texture2D[] icons = new Texture2D[iconSizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = icon;
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, icons);
#pragma warning restore 0618
            AssetDatabase.SaveAssets();
        }
    }
}
