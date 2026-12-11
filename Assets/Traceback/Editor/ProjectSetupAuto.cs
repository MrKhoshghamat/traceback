using UnityEditor;
using UnityEngine;

namespace Traceback.EditorTools
{
    // Runs the setup once after load when something is missing, for example on a fresh checkout.
    [InitializeOnLoad]
    internal static class ProjectSetupAuto
    {
        static ProjectSetupAuto()
        {
            EditorApplication.delayCall += RunIfNeeded;
        }

        private static void RunIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (!ProjectSetup.IsComplete())
            {
                Debug.Log("Traceback: project setup incomplete, running setup.");
                ProjectSetup.Run();
            }
        }
    }
}
