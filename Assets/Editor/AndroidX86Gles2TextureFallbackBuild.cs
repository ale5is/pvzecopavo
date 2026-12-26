#if UNITY_EDITOR
using UnityEditor;

namespace PavoPvZ.Editor
{
    // Temporary x86-only emulator validation. Production builds remain ARMv7/ARM64.
    public static class AndroidX86Gles2TextureFallbackBuild
    {
        public static void Build()
        {
            AndroidArchitecture originalArchitectures = PlayerSettings.Android.targetArchitectures;
            try
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.X86;
                BuildCI.BuildAndroidGLES2();
            }
            finally
            {
                PlayerSettings.Android.targetArchitectures = originalArchitectures;
            }
        }
    }
}
#endif
