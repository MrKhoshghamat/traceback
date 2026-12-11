using System;

namespace Traceback.Presentation
{
    public static class ScreenRegistry
    {
        // Set by the combat screen before the scene loads. Null means "not available yet".
        public static Func<IScreenView> CombatFactory;
    }
}
