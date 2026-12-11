using UnityEngine;

namespace Traceback.Presentation
{
    // Registers the combat screen before the first scene loads.
    public static class CombatScreenInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            ScreenRegistry.CombatFactory = () => new CombatScreen();
        }
    }
}
