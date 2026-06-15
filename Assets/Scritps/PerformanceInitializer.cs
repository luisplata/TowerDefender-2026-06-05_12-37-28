using UnityEngine;

namespace Scritps
{
    /// <summary>
    /// Initializes project-wide performance settings at runtime.
    /// </summary>
    public static class PerformanceInitializer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            // Lock frame rate to 60 FPS as requested
            Application.targetFrameRate = 60;
            
            // Log for verification
            Debug.Log($"[Performance] Target Frame Rate set to: {Application.targetFrameRate}");
            
            // Ensure VSync is handled (already set in Project Settings, but good for runtime)
            QualitySettings.vSyncCount = 1;
        }
    }
}
