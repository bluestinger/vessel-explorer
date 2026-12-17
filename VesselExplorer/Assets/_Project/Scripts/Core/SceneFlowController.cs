using UnityEngine.SceneManagement;

namespace VesselExplorer.Core
{
    /// <summary>Canonical scene names (Assets/_Project/Scenes/).</summary>
    public static class SceneNames
    {
        public const string Bootstrap = "Bootstrap";
        public const string MedicalLab = "MedicalLab";
        public const string VesselMicroWorld = "VesselMicroWorld";
        public const string ChallengeRoom = "ChallengeRoom";
    }

    /// <summary>Scene transitions paired with GameManager state updates.</summary>
    public static class SceneFlowController
    {
        /// <summary>场景 0 → 场景 1: from the entry lobby into the medical lab.</summary>
        public static void EnterLab()
        {
            var gm = CoreSystems.Ensure();
            gm.SetState(AppState.Lab);
            SceneManager.LoadScene(SceneNames.MedicalLab);
        }

        /// <summary>Phase 2 entry point: into the microscopic vessel world (场景 1).</summary>
        public static void EnterArteryWorld()
        {
            var gm = CoreSystems.Ensure();
            gm.SetState(AppState.ArteryWorld);
            SceneManager.LoadScene(SceneNames.VesselMicroWorld);
        }

        /// <summary>Back to the medical lab from the vessel world.</summary>
        public static void ReturnToLab()
        {
            var gm = CoreSystems.Ensure();
            gm.SetState(AppState.Lab);
            SceneManager.LoadScene(SceneNames.MedicalLab);
        }
    }
}
