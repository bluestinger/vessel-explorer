using System.Collections;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace VesselExplorer.Tests
{
    /// <summary>
    /// Play Mode scene structure checks (Phase 1 acceptance): scenes load and
    /// contain the full XR setup. Does not require a physical headset.
    /// </summary>
    public class SceneStructurePlayModeTests
    {
        [UnityTest]
        public IEnumerator BootstrapScene_LoadsAndHasEntryCamera()
        {
            SceneManager.LoadScene("Bootstrap");
            yield return null;

            var camera = Object.FindFirstObjectByType<Camera>();
            Assert.NotNull(camera, "Bootstrap needs an entry camera");
            Assert.NotNull(Object.FindFirstObjectByType<Light>(), "Bootstrap needs a light");
        }

        [UnityTest]
        public IEnumerator MedicalLab_LoadsAndHasFullXrSetup()
        {
            SceneManager.LoadScene("MedicalLab");
            yield return null;

            Assert.NotNull(Object.FindFirstObjectByType<XROrigin>(), "XR Origin rig");
            Assert.NotNull(Object.FindFirstObjectByType<LocomotionMediator>(), "locomotion mediator");
            Assert.NotNull(Object.FindFirstObjectByType<TeleportationProvider>(), "teleportation provider");
            Assert.NotNull(Object.FindFirstObjectByType<TeleportationArea>(), "teleportable floor");
            Assert.NotNull(Object.FindFirstObjectByType<XRGrabInteractable>(), "grab interactable");
            Assert.NotNull(GameObject.Find("ArteryEntrance"), "portal into the vessel world");
        }

        [UnityTest]
        public IEnumerator VesselMicroWorld_LoadsAndHasCoreObjects()
        {
            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;

            Assert.NotNull(GameObject.Find("VesselEnvironment"), "scene root");
            Assert.NotNull(GameObject.Find("VesselWall"), "vessel wall");
            Assert.NotNull(GameObject.Find("Endothelium"), "endothelium layer");
            Assert.NotNull(GameObject.Find("BloodFlow"), "blood flow root");
            Assert.NotNull(GameObject.Find("Plaques"), "plaque layer");
            Assert.NotNull(GameObject.Find("XRRig"), "XR rig");
            Assert.NotNull(GameObject.Find("Pcsk9Sample"), "PCSK9 knowledge object");
            Assert.NotNull(GameObject.Find("Macrophage1"), "macrophage knowledge object");
            Assert.NotNull(GameObject.Find("PhysioExperiment"), "physio experiment controller");
            Assert.NotNull(GameObject.Find("TubeFloor"), "floor collider so gravity lands inside the vessel");
            Assert.NotNull(GameObject.Find("TutorNPC"), "AI tutor NPC");
            Assert.NotNull(GameObject.Find("QuestSystem"), "quest/challenge/score managers");
            // Structure checks stay name-based: this assembly cannot reference Assembly-CSharp.
        }
    }
}
