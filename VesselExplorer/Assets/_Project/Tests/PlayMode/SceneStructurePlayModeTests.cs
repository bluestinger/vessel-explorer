using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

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
            var panel = GameObject.Find("TaskPanel");
            var body = panel.GetComponent<Rigidbody>();
            var grab = panel.GetComponent<XRGrabInteractable>();
            Assert.IsTrue(body.isKinematic && !body.useGravity);
            Assert.IsFalse(grab.throwOnDetach || grab.forceGravityOnDetach);
            Assert.IsTrue(grab.useDynamicAttach && !grab.trackRotation && !grab.trackScale);
            var floor = GameObject.Find("LabFloor").GetComponent<BoxCollider>();
            Assert.IsTrue(floor.enabled && !floor.isTrigger && floor.bounds.size.y >= 0.5f);
            Assert.AreEqual(0f, floor.bounds.max.y, 0.001f);
            var cube = GameObject.Find("InteractableCube").GetComponent<Rigidbody>();
            Assert.IsTrue(cube.isKinematic && !cube.useGravity);
            var cubeGrab = cube.GetComponent<XRGrabInteractable>();
            Assert.IsFalse(cubeGrab.forceGravityOnDetach || cubeGrab.throwOnDetach);
            float y = cube.position.y;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(y, cube.position.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator MedicalLab_LowStartupPoseRecoversAndControlsClearTheFloor()
        {
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            yield return null;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var tracking = rig.CameraFloorOffsetObject.transform;
            var root = rig.Origin.transform;
            var floor = GameObject.Find("LabFloor").GetComponent<BoxCollider>();
            var guard = System.Array.Find(floor.GetComponents<MonoBehaviour>(),
                component => component != null && component.GetType().Name == "LabEyeHeight");
            Assert.NotNull(guard);
            var panel = GameObject.Find("TaskPanel").GetComponent<RectTransform>();
            var initialOffset = tracking.localPosition;
            var initialRoot = root.position;
            var corners = new Vector3[4];
            void CheckClearance()
            {
                foreach (var rect in new[] { panel, (RectTransform)panel.Find("VolumeSlider"),
                                              (RectTransform)panel.Find("QuitButton") })
                {
                    rect.GetWorldCorners(corners);
                    foreach (var corner in corners)
                        Assert.GreaterOrEqual(corner.y - floor.bounds.max.y, 0.119f, rect.name);
                }
            }
            try
            {
                // PICO emulator repro: eyes only 10 cm above the floor at scene entry.
                tracking.localPosition += Vector3.up * (0.10f - rig.CameraInOriginSpaceHeight);
                yield return null;
                Assert.AreEqual(1.50f, rig.CameraInOriginSpaceHeight, 0.015f);
                CheckClearance();
                yield return new WaitForSecondsRealtime(0.25f);
                Assert.AreEqual(1.50f, rig.CameraInOriginSpaceHeight, 0.015f);

                // Recalibration must replace the fallback, including at a seated height.
                tracking.localPosition += Vector3.up * (1.05f - rig.CameraInOriginSpaceHeight);
                yield return null;
                Assert.AreEqual(1.05f, rig.CameraInOriginSpaceHeight, 0.015f);
                root.position -= Vector3.up * 2f;
                yield return null;
                Assert.GreaterOrEqual(root.position.y, floor.bounds.max.y - 0.15f);
                CheckClearance();

                // The panel alone must still clear the floor when no camera correction is active.
                guard.enabled = false;
                tracking.localPosition += Vector3.up * (0.10f - rig.CameraInOriginSpaceHeight);
                yield return null;
                CheckClearance();
            }
            finally
            {
                root.position = initialRoot;
                tracking.localPosition = initialOffset;
                guard.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator MedicalLab_PanelTracksEyeHeightUntilGrab_ThenStaysPutAndCanBeRecalled()
        {
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            yield return null; // Let the first tracked pose and FaceCamera.LateUpdate settle.
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var eye = rig.Camera.transform;
            var tracking = rig.CameraFloorOffsetObject.transform;
            var panel = GameObject.Find("TaskPanel");
            var grab = panel.GetComponent<XRGrabInteractable>();
            var toggle = GameObject.Find("TaskPanelToggle");
            Vector3 initialOffset = tracking.localPosition;
            var hand = new GameObject("LabTestHand");
            try
            {
                Assert.AreEqual(0.12f, panel.transform.position.y - eye.position.y, 0.005f);
                float before = panel.transform.position.y;
                tracking.localPosition += Vector3.up * 0.35f;
                yield return null;
                Assert.Greater(panel.transform.position.y, before + 0.25f);
                Assert.AreEqual(0.12f, panel.transform.position.y - eye.position.y, 0.005f);

                hand.transform.position = panel.transform.Find("GrabHandle").position;
                var trigger = hand.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 0.04f;
                var grip = hand.AddComponent<XRDirectInteractor>();
                yield return null;
                grip.StartManualInteraction((IXRSelectInteractable)grab);
                Assert.IsTrue(grab.isSelected);
                float start = panel.transform.position.y;
                hand.transform.position += Vector3.up * 0.3f;
                yield return new WaitForSecondsRealtime(0.35f);
                grip.EndManualInteraction();
                yield return null;
                var placed = panel.transform.position;
                Assert.Greater(placed.y, start + 0.15f);
                tracking.localPosition = initialOffset;
                yield return new WaitForSecondsRealtime(0.5f);
                Assert.Less(Vector3.Distance(placed, panel.transform.position), 0.005f);
                var body = panel.GetComponent<Rigidbody>();
                Assert.IsTrue(body.isKinematic && !body.useGravity);

                toggle.SendMessage("Toggle");
                Assert.IsFalse(panel.activeSelf);
                toggle.SendMessage("Toggle");
                yield return null;
                Assert.IsTrue(panel.activeSelf);
                Assert.AreEqual(0.12f, panel.transform.position.y - eye.position.y, 0.005f);
            }
            finally
            {
                tracking.localPosition = initialOffset;
                Object.Destroy(hand);
            }
        }

        [UnityTest]
        public IEnumerator MedicalLab_EmulatorTriggerOnlyGrabsHoveredCube()
        {
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var right = rig.CameraFloorOffsetObject.transform.Find("Right Controller");
            var type = System.Type.GetType("VesselExplorer.Core.EmulatorControllerView, Assembly-CSharp", true);
            var preview = (Behaviour)rig.gameObject.AddComponent(type);
            yield return null;
            right.gameObject.SetActive(true);
            var ray = right.GetComponentInChildren<NearFarInteractor>(true);
            var cube = GameObject.Find("InteractableCube").GetComponent<XRGrabInteractable>();
            cube.ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase.Dynamic);
            Assert.AreEqual(InteractableFarAttachMode.Far, cube.farAttachMode);
            Assert.IsTrue(cube.useDynamicAttach);
            var block = new MaterialPropertyBlock();
            Color Tint()
            {
                cube.GetComponent<Renderer>().GetPropertyBlock(block);
                return block.GetColor("_BaseColor");
            }
            var press = ray.uiPressInput;
            press.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            void Trigger(bool down)
            {
                press.manualPerformed = down;
                press.manualValue = down ? 1 : 0;
                preview.SendMessage("PollLabInputs");
            }
            var manager = ray.interactionManager;
            if (ray.IsHovering(cube)) manager.HoverExit(ray, (IXRHoverInteractable)cube);
            var entrance = GameObject.Find("ArteryEntrance").GetComponent<XRSimpleInteractable>();
            if (ray.IsHovering(entrance)) manager.HoverExit(ray, (IXRHoverInteractable)entrance);
            Trigger(false);
            Trigger(true);
            Assert.IsFalse(ray.selectInput.ReadIsPerformed(), "A UI press should stay a UI press");
            manager.HoverEnterUnconditionally(ray, entrance);
            Trigger(true);
            Assert.IsFalse(ray.selectInput.ReadIsPerformed(), "Dragging a slider across the portal must not enter");
            manager.HoverExit(ray, (IXRHoverInteractable)entrance);
            manager.HoverEnterUnconditionally(ray, cube);
            Assert.IsTrue(ray.IsHovering(cube));
            Assert.Greater(Tint().g, Tint().r, "The cube should turn teal when aimed at");
            Trigger(true);
            Assert.IsFalse(ray.selectInput.ReadIsPerformed(), "Moving from a slider must not grab the cube");
            Trigger(false);
            Trigger(true);
            Assert.IsTrue(ray.selectInput.ReadWasPerformedThisFrame());
            Assert.IsTrue(ray.selectInput.ReadIsPerformed());
            ray.StartManualInteraction((IXRSelectInteractable)cube);
            Assert.IsTrue(cube.isSelected);
            Assert.Greater(Tint().r, Tint().b, "The held cube should turn amber");
            // Fixed grip position, only the aim rotates, as in PICO's desktop mode.
            var origin = ray.curveOrigin;
            var initialRotation = origin.rotation;
            var initialPosition = origin.position;
            var before = cube.transform.position;
            try
            {
                origin.rotation = Quaternion.AngleAxis(25f, origin.up) * initialRotation;
                cube.ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase.Dynamic);
                Assert.Less(Vector3.Distance(initialPosition, origin.position), 0.001f);
                Assert.Greater(Vector3.Distance(before, cube.transform.position), 0.05f,
                    "Rotating the ray with a stationary hand must move the held cube");
            }
            finally
            {
                origin.rotation = initialRotation;
            }
            manager.HoverExit(ray, (IXRHoverInteractable)cube);
            Trigger(true);
            Assert.IsTrue(ray.selectInput.ReadIsPerformed(), "The cube should stay grabbed away from the initial hit");
            // The controller ray reaches the ring while the cube is still in front of it.
            origin.forward = (entrance.transform.position - origin.position).normalized;
            cube.ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase.Dynamic);
            Assert.Greater(Vector3.Distance(cube.transform.position, entrance.transform.position), 0.7f);
            Trigger(false);
            Assert.IsTrue(ray.selectInput.ReadWasCompletedThisFrame());
            Assert.IsFalse(ray.selectInput.ReadIsPerformed());
            ray.EndManualInteraction();
            Assert.IsFalse(cube.isSelected);
            preview.enabled = false;
            Assert.IsNull(ray.selectInput.bypass);
            yield return null;
            Assert.AreEqual("VesselMicroWorld", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator MedicalLab_MissedDropReturnsHomeAndProjectedDropEnters()
        {
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            yield return null;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var hand = rig.CameraFloorOffsetObject.transform.Find("Right Controller");
            hand.gameObject.SetActive(true);
            var ray = hand.GetComponentInChildren<NearFarInteractor>(true);
            var cube = GameObject.Find("InteractableCube").GetComponent<XRGrabInteractable>();
            var home = new Pose(cube.transform.position, cube.transform.rotation);
            var entrance = GameObject.Find("ArteryEntrance").transform;
            var aim = ray.curveOrigin;
            var eye = rig.Camera.transform;
            ray.StartManualInteraction((IXRSelectInteractable)cube);
            Assert.IsTrue(cube.isSelected);
            aim.forward = Vector3.left;
            cube.transform.SetPositionAndRotation(new Vector3(-1f, 0.25f, 1f), Quaternion.Euler(25f, 45f, 80f));
            ray.EndManualInteraction();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreEqual("MedicalLab", SceneManager.GetActiveScene().name);
            Assert.Less(Vector3.Distance(home.position, cube.transform.position), 0.001f);
            Assert.Less(Quaternion.Angle(home.rotation, cube.transform.rotation), 0.01f);

            // The trigger can be used again without reaching for the floor. A cube
            // in front of the ring can visually overlap it without collider contact.
            hand.gameObject.SetActive(true);
            ray.StartManualInteraction((IXRSelectInteractable)cube);
            Assert.IsTrue(cube.isSelected);
            aim.forward = Vector3.left;
            cube.transform.position = Vector3.Lerp(eye.position, entrance.position, 0.5f);
            Assert.Greater(Vector3.Distance(cube.transform.position, entrance.position), 1f);
            Assert.AreEqual("MedicalLab", SceneManager.GetActiveScene().name);
            ray.EndManualInteraction();
            yield return null;
            Assert.AreEqual("VesselMicroWorld", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator MedicalLab_EmulatorTriggerEntersPortalWithoutCube()
        {
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var hand = rig.CameraFloorOffsetObject.transform.Find("Right Controller");
            var type = System.Type.GetType("VesselExplorer.Core.EmulatorControllerView, Assembly-CSharp", true);
            var preview = (Behaviour)rig.gameObject.AddComponent(type);
            yield return null;
            hand.gameObject.SetActive(true);
            var ray = hand.GetComponentInChildren<NearFarInteractor>(true);
            var cube = GameObject.Find("InteractableCube").GetComponent<XRGrabInteractable>();
            var entrance = GameObject.Find("ArteryEntrance").GetComponent<XRSimpleInteractable>();
            var press = ray.uiPressInput;
            press.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            press.manualPerformed = false;
            press.manualValue = 0;
            preview.SendMessage("PollLabInputs");
            if (ray.IsHovering(cube)) ray.interactionManager.HoverExit(ray, (IXRHoverInteractable)cube);
            if (!ray.IsHovering(entrance)) ray.interactionManager.HoverEnterUnconditionally(ray, entrance);
            press.manualPerformed = true;
            press.manualValue = 1;
            preview.SendMessage("PollLabInputs");
            Assert.IsTrue(ray.selectInput.ReadWasPerformedThisFrame());
            Assert.IsTrue(ray.selectInput.ReadIsPerformed());
            Assert.IsFalse(cube.isSelected);
            ray.StartManualInteraction((IXRSelectInteractable)entrance);
            yield return null;
            Assert.AreEqual("VesselMicroWorld", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator EmulatorControllers_GripAndRayStayTogether_ValidPoseRestored()
        {
            var type = System.Type.GetType("VesselExplorer.Core.EmulatorControllerView, Assembly-CSharp", true);
            foreach (var scene in new[] { "MedicalLab", "VesselMicroWorld" })
            {
                SceneManager.LoadScene(scene);
                yield return null;
                var rig = Object.FindFirstObjectByType<XROrigin>();
                var camera = rig.Camera;
                var space = rig.CameraFloorOffsetObject.transform;
                var left = space.Find("Left Controller");
                var right = space.Find("Right Controller");
                Assert.IsNull(rig.GetComponent(type), "Normal editor tracking must not be modified");
                var preview = (Behaviour)rig.gameObject.AddComponent(type);
                yield return null;
                // Run both paths even in a batch editor without any tracked devices.
                left.gameObject.SetActive(false);
                preview.SendMessage("UpdateGrips");
                var visual = space.Find("Left Grip Offset/Left Standby/Left Controller Visual");
                Assert.NotNull(visual);
                Assert.IsTrue(visual.gameObject.activeInHierarchy);
                Assert.IsFalse(left.Find("Near-Far Interactor").gameObject.activeInHierarchy);
                left.gameObject.SetActive(true);
                right.gameObject.SetActive(true);
                var rotation = Quaternion.Euler(12f, 15f, 0f);
                left.localPosition = camera.transform.localPosition;
                right.localPosition = left.localPosition + new Vector3(0.2f, 1.3f, 0.3f);
                right.localRotation = rotation;
                preview.SendMessage("UpdateGrips");
                Assert.AreSame(left, visual.parent);
                foreach (var hand in new[] { left, right })
                {
                    var model = hand.Find(hand.name + " Visual");
                    var ray = hand.Find("Near-Far Interactor");
                    Assert.NotNull(model, hand.name);
                    Assert.NotNull(ray, hand.name);
                    Assert.IsTrue(model.gameObject.activeInHierarchy);
                    Assert.Greater(model.GetComponentsInChildren<MeshRenderer>().Length, 0);
                    var view = camera.WorldToViewportPoint(hand.position);
                    Assert.AreEqual(hand == left ? 0.23f : 0.77f, view.x, 0.01f);
                    Assert.AreEqual(0.225f, view.y, 0.01f);
                    Assert.AreEqual(0.54f, view.z, 0.01f);
                    Assert.Less(Vector3.Distance(hand.position, ray.position), 0.01f);
                    Assert.Less(Vector3.Distance(hand.position, model.position), 0.07f);
                }
                // Offscreen raw poses should continue moving after the initial correction.
                foreach (var hand in new[] { left, right })
                {
                    var placed = hand.position;
                    hand.localPosition += Vector3.right * .02f;
                    preview.SendMessage("UpdateGrips");
                    Assert.AreEqual(.02f, Vector3.Distance(placed, hand.position), .002f, hand.name);
                    Assert.Less(Vector3.Distance(hand.position, hand.Find("Near-Far Interactor").position), .01f);
                }
                Assert.Less(Quaternion.Angle(rotation, right.localRotation), 0.1f);
                var valid = camera.ViewportToWorldPoint(new Vector3(0.64f, 0.45f, 0.5f));
                right.localPosition = space.InverseTransformPoint(valid);
                preview.SendMessage("UpdateGrips");
                Assert.Less(Vector3.Distance(valid, right.position), 0.001f);
                left.localPosition = right.localPosition;
                preview.SendMessage("UpdateGrips");
                Assert.Greater(Vector3.Distance(left.position, right.position), 0.05f);
                preview.enabled = false;
                Assert.Less(Vector3.Distance(valid, right.position), 0.001f);
            }
        }

        [UnityTest]
        public IEnumerator OpeningMusic_CrossfadesToSingleVesselLoop_AndBack()
        {
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            var opening = GameObject.Find("OpeningMusic").GetComponent<AudioSource>();
            Assert.AreEqual("VesselOverture", opening.clip.name);
            Assert.AreEqual(48f, opening.clip.length, .1f);
            Assert.IsTrue(opening.loop);
            Assert.AreEqual(0f, opening.spatialBlend);
            Assert.NotNull(Camera.main.GetComponent<AudioListener>());
            foreach (var scene in new[] { "MedicalLab", "VesselMicroWorld" })
            {
                SceneManager.LoadScene(scene);
                yield return null;
                yield return new WaitForSecondsRealtime(.6f);
                Assert.AreSame(opening, GameObject.Find("OpeningMusic").GetComponent<AudioSource>());
                if (scene == "MedicalLab")
                {
                    Assert.AreEqual("VesselOverture", opening.clip.name);
                    Assert.Greater(opening.volume, 0f);
                }
                else
                {
                    Assert.IsFalse(opening.isPlaying);
                    Assert.IsNull(opening.clip);
                }
                var sfx = GameObject.Find("SfxPlayer").GetComponent<AudioSource>();
                Assert.IsTrue(sfx.isActiveAndEnabled && !sfx.mute && sfx.volume > 0f, scene);
                Assert.IsFalse(sfx.loop);
                var bed = sfx.transform.Find("VesselAmbience")?.GetComponent<AudioSource>();
                int loopCount = 0;
                foreach (var source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                {
                    if (source.gameObject.scene.name != scene || !source.loop) continue;
                    ++loopCount;
                    Assert.AreSame(bed, source);
                }
                if (scene == "VesselMicroWorld")
                {
                    Assert.AreEqual(1, loopCount);
                    Assert.NotNull(bed);
                    Assert.IsTrue(bed.isActiveAndEnabled && !bed.mute && bed.loop);
                    Assert.AreEqual("ambience_vessel", bed.clip.name);
                    Assert.AreEqual(12f, bed.clip.length, .01f);
                    Assert.AreEqual(2, bed.clip.channels);
                    Assert.AreEqual(0f, bed.spatialBlend);
                    Assert.That(bed.volume, Is.InRange(.001f, .19f));
                    var voice = GameObject.Find("TutorNPC").GetComponent<AudioSource>();
                    Assert.IsTrue(voice.isActiveAndEnabled && !voice.mute && voice.volume > 0f);
                    Assert.IsFalse(voice.loop || voice.playOnAwake);
                    // Batch-mode runners can have audio output disabled. If speech is
                    // audible, the background should be playing quietly alongside it.
                    if (voice.isPlaying)
                    {
                        Assert.IsTrue(bed.isPlaying);
                        Assert.AreEqual(.055f, bed.volume, .002f);
                    }
                    voice.Stop();
                    yield return new WaitForSecondsRealtime(1.2f);
                    Assert.AreEqual(.19f, bed.volume, .002f);
                    Assert.AreSame(bed, sfx.transform.Find("VesselAmbience").GetComponent<AudioSource>());
                }
                else
                {
                    Assert.IsNull(bed);
                    Assert.AreEqual(0, loopCount);
                }
            }
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            Assert.IsNull(GameObject.Find("VesselAmbience"));
            Assert.AreEqual("VesselOverture", opening.clip.name);
        }

        [UnityTest]
        public IEnumerator EmulatorNavigation_StepsInFourDirectionsAndRecallsHiddenPanels()
        {
            var enter = System.Type.GetType("VesselExplorer.Core.SceneFlowController, Assembly-CSharp", true);
            enter.GetMethod("EnterArteryWorld").Invoke(null, null);
            yield return null;
            yield return null;
            yield return null;
            var env = GameObject.Find("VesselEnvironment").transform;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var eye = rig.Camera.transform;
            var type = System.Type.GetType("VesselExplorer.Core.EmulatorControllerView, Assembly-CSharp", true);
            Assert.IsNull(env.Find("EmulatorNavigation"));
            var preview = (Behaviour)rig.gameObject.AddComponent(type);
            yield return null;
            yield return null;
            var toolbar = env.Find("EmulatorNavigation");
            Assert.NotNull(toolbar);
            var tasks = env.Find("QuestPanel");
            var controls = env.Find("ArteryPanel");
            var knowledge = env.Find("InfoBubble");
            void Press(string key)
            {
                Canvas.ForceUpdateCanvases();
                var button = toolbar.Find(key == "Menu" ? key : "Actions/" + key).GetComponent<Button>();
                Assert.IsTrue(button.isActiveAndEnabled, key);
                var point = rig.Camera.WorldToViewportPoint(button.transform.position);
                Assert.That(point.x, Is.InRange(0f, 1f), key);
                Assert.That(point.y, Is.InRange(0f, 1f), key);
                var start = eye.TransformPoint(.17f, -.08f, .2f);
                var target = button.transform.position;
                var pointer = new TrackedDeviceEventData(EventSystem.current)
                {
                    pointerId = -100, button = PointerEventData.InputButton.Left, layerMask = ~0,
                    rayPoints = new List<Vector3> { start, target + (target - start).normalized * .04f }
                };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                Assert.IsNotEmpty(hits, key);
                Assert.AreSame(button.gameObject, hits[0].gameObject, key);
                pointer.pointerCurrentRaycast = hits[0];
                pointer.position = hits[0].screenPosition;
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            }
            Press("Menu");
            yield return null;
            var start = eye.position;
            Press("Forward");
            Assert.AreEqual(start.z + .75f, eye.position.z, .02f);
            yield return null;
            Press("Back");
            Assert.AreEqual(start.z, eye.position.z, .02f);
            yield return null;
            Press("Left");
            Assert.AreEqual(start.x - .3f, eye.position.x, .02f);
            yield return null;
            Press("Right");
            Assert.Less(Vector3.Distance(start, eye.position), .02f);
            yield return null;
            Press("Tasks");
            Press("Controls");
            Assert.IsFalse(tasks.gameObject.activeSelf || controls.gameObject.activeSelf);
            Assert.IsTrue(toolbar.gameObject.activeInHierarchy);
            yield return null;
            Press("Tasks");
            Press("Controls");
            Assert.IsTrue(tasks.gameObject.activeInHierarchy && controls.gameObject.activeInHierarchy);
            Press("Knowledge");
            yield return null;
            Assert.IsTrue(knowledge.gameObject.activeSelf);
            Assert.IsNotEmpty(knowledge.Find("Body").GetComponent<TMP_Text>().text);
            Press("Knowledge");
            Assert.IsFalse(knowledge.gameObject.activeSelf);
            Press("Forward");
            yield return null;
            Press("Reset");
            yield return null;
            Assert.Less(Vector3.Distance(start, eye.position), .02f);
            GameObject.Find("QuestFlow").SendMessage("BeginChallengeSequence");
            yield return null;
            Assert.IsFalse(toolbar.gameObject.activeSelf);
            preview.enabled = false;
            Assert.IsFalse(toolbar.gameObject.activeSelf);
            enter.GetMethod("ReturnToLab").Invoke(null, null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator VesselSamples_AdvanceInOrder_AndRestoreCurrentQuest()
        {
            const string progress = "ve.completedQuests", mastered = "ve.masteredNodes", score = "ve.challenge";
            bool hadProgress = PlayerPrefs.HasKey(progress), hadMastered = PlayerPrefs.HasKey(mastered);
            bool hadScore = PlayerPrefs.HasKey(score);
            string oldProgress = PlayerPrefs.GetString(progress), oldMastered = PlayerPrefs.GetString(mastered);
            int oldScore = PlayerPrefs.GetInt(score);
            try
            {
                PlayerPrefs.SetString(progress, "q_plaque");
                PlayerPrefs.SetString(mastered, "q_plaque,plaque,pcsk9");
                var enter = System.Type.GetType("VesselExplorer.Core.SceneFlowController, Assembly-CSharp", true)
                    .GetMethod("EnterArteryWorld");
                enter.Invoke(null, null);
                yield return null;
                yield return null;
                yield return null;
                var env = GameObject.Find("VesselEnvironment").transform;
                var hand = Object.FindFirstObjectByType<XROrigin>().CameraFloorOffsetObject.transform.Find("Right Controller");
                hand.gameObject.SetActive(true);
                var ray = hand.GetComponentInChildren<NearFarInteractor>(true);
                var ldl = env.Find("LdlSample").GetComponent<XRGrabInteractable>();
                var protein = env.Find("Pcsk9Sample").GetComponent<XRGrabInteractable>();
                var row = env.Find("QuestPanel/Row2").GetComponent<TMP_Text>();
                var count = env.Find("QuestPanel/ScoreLine").GetComponent<TMP_Text>();
                void Grab(XRGrabInteractable specimen)
                {
                    ray.StartManualInteraction((IXRSelectInteractable)specimen);
                    Assert.IsTrue(specimen.isSelected);
                    ray.EndManualInteraction();
                }
                Grab(protein);
                StringAssert.Contains("1 / 5", count.text);
                Grab(ldl);
                StringAssert.StartsWith("当前", row.text);
                StringAssert.Contains("2 / 5", count.text);
                Assert.AreEqual("q_plaque,q_ldl", PlayerPrefs.GetString(progress));
                Grab(ldl);
                StringAssert.Contains("2 / 5", count.text);
                Grab(protein);
                StringAssert.StartsWith("完成", row.text);
                StringAssert.Contains("3 / 5", count.text);
                Assert.AreEqual("q_plaque,q_ldl,q_pcsk9", PlayerPrefs.GetString(progress));

                var exercise = env.Find("ArteryPanel/ExperimentPage/ExerciseSlider").GetComponent<Slider>();
                exercise.value = .8f; // Trying the slider early cannot finish the demo.
                StringAssert.Contains("3 / 5", count.text);
                env.Find("MacroPhageDemo").SendMessage("RunDemo");
                yield return new WaitForSeconds(2.8f);
                StringAssert.Contains("4 / 5", count.text);
                exercise.value = .9f;
                Assert.IsFalse(env.Find("ChallengePanel").gameObject.activeSelf);
                exercise.value = .3f;
                exercise.value = .7f;
                Assert.IsTrue(env.Find("ChallengePanel").gameObject.activeSelf);
                Assert.AreEqual("q_plaque,q_ldl,q_pcsk9,q_demo,q_exercise", PlayerPrefs.GetString(progress));

                // Simulate the previous build's one-step-behind save. An entity visit
                // is insufficient, but q_ldl in the score history proves completion.
                PlayerPrefs.SetString(progress, "q_plaque");
                PlayerPrefs.SetString(mastered, "q_plaque,plaque,ldl_particle,q_ldl,pcsk9");
                enter.Invoke(null, null);
                yield return null;
                yield return null;
                yield return null;
                row = GameObject.Find("VesselEnvironment/QuestPanel/Row2").GetComponent<TMP_Text>();
                StringAssert.StartsWith("当前", row.text);
                Assert.AreEqual("q_plaque,q_ldl", PlayerPrefs.GetString(progress));
            }
            finally
            {
                if (hadProgress) PlayerPrefs.SetString(progress, oldProgress); else PlayerPrefs.DeleteKey(progress);
                if (hadMastered) PlayerPrefs.SetString(mastered, oldMastered); else PlayerPrefs.DeleteKey(mastered);
                if (hadScore) PlayerPrefs.SetInt(score, oldScore); else PlayerPrefs.DeleteKey(score);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator InfoBubble_FitsWrappedTextAndShrinksWithoutRelatedItems()
        {
            var enter = System.Type.GetType("VesselExplorer.Core.SceneFlowController, Assembly-CSharp", true);
            enter.GetMethod("EnterArteryWorld").Invoke(null, null);
            yield return null;
            yield return null;
            yield return null;
            var env = GameObject.Find("VesselEnvironment").transform;
            var panel = (RectTransform)env.Find("InfoBubble");
            var bg = (RectTransform)panel.Find("Background");
            var handle = panel.Find("GrabHandle");
            var title = panel.Find("Title").GetComponent<TMP_Text>();
            var body = panel.Find("Body").GetComponent<TMP_Text>();
            var related = panel.Find("Related").GetComponent<TMP_Text>();
            var close = (RectTransform)panel.Find("CloseButton");
            var bubble = panel.GetComponent("InfoBubble");
            // Invoke just the knowledge-card listener to avoid scoring simulated selections.
            var select = bubble.GetType().GetMethod("OnSelected",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var eventType = select.GetParameters()[0].ParameterType;
            float Bottom(RectTransform rect) => rect.localPosition.y + rect.rect.yMin;
            float Top(RectTransform rect) => rect.localPosition.y + rect.rect.yMax;
            float Show(string id)
            {
                var evt = System.Activator.CreateInstance(eventType);
                eventType.GetField("EntityId").SetValue(evt, id);
                select.Invoke(bubble, new[] { evt });
                Assert.IsTrue(panel.gameObject.activeSelf);
                Assert.AreEqual(panel.rect.height, bg.rect.height, .01f);
                Assert.Greater(handle.localPosition.y, Top(bg));
                Assert.Greater(Bottom(close), Top(body.rectTransform));
                Assert.Greater(Bottom(title.rectTransform), Top(body.rectTransform));
                Assert.GreaterOrEqual(Bottom(body.rectTransform), Top(related.rectTransform) - .01f);
                Assert.Greater(Bottom(related.rectTransform) - Bottom(bg), 16f);
                foreach (var label in new[] { title, body, related })
                {
                    if (string.IsNullOrEmpty(label.text)) continue;
                    label.ForceMeshUpdate();
                    Assert.IsFalse(label.isTextTruncated, id);
                    Assert.Greater(label.textInfo.characterCount, 0, id);
                    var bottom = label.rectTransform.localPosition.y + label.textBounds.min.y;
                    Assert.Greater(bottom, Bottom(bg) + 8f, id);
                }
                return bg.rect.height;
            }
            float initial = Show("ldl_particle");
            StringAssert.Contains("内皮功能障碍", related.text);
            Assert.GreaterOrEqual(related.textInfo.lineCount, 7);
            float header = Top(close);
            var width = body.rectTransform.rect.width;
            body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * .7f);
            Assert.Greater(Show("ldl_particle"), initial);
            body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            Assert.Less(Show("red_blood_cell"), initial);
            Assert.AreEqual(0f, related.rectTransform.rect.height, .01f);
            Assert.AreEqual(header, Top(close), .01f);
            Show("pcsk9");
            bubble.SendMessage("ResetPanel");
            Assert.AreEqual(initial, Show("ldl_particle"), .01f);
        }

        [UnityTest]
        public IEnumerator VesselBounds_ContainSamplesPanelsAndBloodFlow_AfterNarrowing()
        {
            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;
            yield return null;
            var env = GameObject.Find("VesselEnvironment").transform;
            var ldl = env.Find("LdlSample");
            var protein = env.Find("Pcsk9Sample");
            var homeLdl = ldl.position;
            var homeProtein = protein.position;
            var lumen = env.Find("ArteryPanel/ExperimentPage/LumenSlider").GetComponent<Slider>();
            lumen.value = .6f;
            var quest = env.Find("QuestPanel");
            var face = quest.GetComponent("FaceCamera");
            face.GetType().GetField("followPosition").SetValue(face, false);
            quest.position = new Vector3(-10, 10, 100);
            ldl.position = new Vector3(6, 8, -20);
            protein.position = new Vector3(-7, -8, 90);
            var flow = env.Find("BloodFlow").GetComponentsInChildren<ParticleSystem>();
            Assert.GreaterOrEqual(flow.Length, 2);
            foreach (var stream in flow)
            {
                stream.Pause();
                stream.SetParticles(new[] { new ParticleSystem.Particle {
                    position = new Vector3(7, 8, 40), startLifetime = 5, remainingLifetime = 5
                } }, 1);
            }
            yield return null;
            foreach (var item in new[] { ldl, protein })
            {
                var sphere = item.GetComponent<SphereCollider>();
                var center = item.TransformPoint(sphere.center);
                float radius = sphere.radius * item.lossyScale.x;
                Assert.IsTrue(item.GetComponent<Rigidbody>().isKinematic);
                Assert.IsFalse(item.GetComponent<XRGrabInteractable>().throwOnDetach);
                Assert.That(center.z, Is.InRange(radius, 60f - radius));
                Assert.Less(new Vector2(center.x, center.y).magnitude + radius, 1.5f);
            }
            Assert.Less(quest.position.z, 60f);
            Assert.Less(new Vector2(quest.position.x, quest.position.y).magnitude, 1.4f);
            foreach (var name in new[] { "Macrophage1", "Macrophage2", "FoamCell1" })
            {
                var cell = env.Find(name);
                var center = cell.TransformPoint(cell.GetComponent<SphereCollider>().center);
                Assert.Less(new Vector2(center.x, center.y).magnitude + cell.GetComponent<SphereCollider>().radius, 1.4f);
            }
            foreach (var stream in flow)
            {
                var particles = new ParticleSystem.Particle[1];
                Assert.AreEqual(1, stream.GetParticles(particles));
                var p = particles[0].position;
                Assert.Less(new Vector2(p.x, p.y).magnitude, 1.2f);
            }
            var placed = ldl.position;
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.Less(Vector3.Distance(placed, ldl.position), .001f);
            lumen.value = 1f;
            env.SendMessage("ResetView");
            yield return null;
            Assert.Less(Vector3.Distance(homeLdl, ldl.position), .001f);
            Assert.Less(Vector3.Distance(homeProtein, protein.position), .001f);
        }

        [UnityTest]
        public IEnumerator VesselReset_RestoresRigHandsAndWindows_PreservesProgress()
        {
            const string key = "ve.completedQuests";
            bool had = PlayerPrefs.HasKey(key);
            string previous = PlayerPrefs.GetString(key);
            try
            {
                PlayerPrefs.SetString(key, "q_plaque");
                SceneManager.LoadScene("VesselMicroWorld");
                yield return null;
                yield return null;
                var env = GameObject.Find("VesselEnvironment").transform;
                var panel = env.Find("ArteryPanel");
                var quest = env.Find("QuestPanel");
                var rig = Object.FindFirstObjectByType<XROrigin>();
                var cam = rig.Camera;
                float entrance = cam.transform.position.z;
                float volume = AudioListener.volume;
                var type = System.Type.GetType("VesselExplorer.Core.EmulatorControllerView, Assembly-CSharp", true);
                var space = rig.CameraFloorOffsetObject.transform;
                space.Find("Right Controller").gameObject.SetActive(false);
                space.Find("Left Controller").gameObject.SetActive(false);
                var controller = (Behaviour)rig.gameObject.AddComponent(type);
                yield return null;
                var right = space.Find("Right Grip Offset/Right Controller");
                var left = space.Find("Left Grip Offset/Left Controller");
                right.gameObject.SetActive(true);
                left.gameObject.SetActive(true);
                var slider = panel.Find("ExperimentPage/FlowSpeedSlider").GetComponent<Slider>();
                slider.value = 1.5f;
                var reset = panel.Find("SettingsPage/ResetButton").GetComponent<Button>();
                var quit = panel.Find("SettingsPage/QuitButton").GetComponent<Button>();
                for (int i = 0; i < 2; i++)
                {
                    rig.transform.position += new Vector3(.4f, .2f, 9f);
                    rig.transform.Rotate(Vector3.up, 105f);
                    right.localRotation = Quaternion.Euler(5, 90, 0);
                    right.localPosition = Vector3.right * 2f;
                    left.localPosition = Vector3.left * 2f;
                    foreach (var window in new[] { panel, quest })
                    {
                        var face = window.GetComponent("FaceCamera");
                        face.GetType().GetField("followPosition").SetValue(face, false);
                        window.position = Vector3.back * 12f;
                    }
                    quest.gameObject.SetActive(false);
                    panel.Find("SettingsTab").GetComponent<Button>().onClick.Invoke();
                    Assert.IsTrue(reset.isActiveAndEnabled && reset.interactable && reset.image.raycastTarget);
                    Assert.Less(reset.transform.localPosition.x, quit.transform.localPosition.x);
                    if (i == 0) reset.onClick.Invoke();
                    else
                    {
                        var pointer = new TrackedDeviceEventData(EventSystem.current)
                        {
                            button = PointerEventData.InputButton.Left, eligibleForClick = true
                        };
                        ExecuteEvents.ExecuteHierarchy(reset.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                        Assert.IsFalse(pointer.eligibleForClick);
                    }
                    controller.SendMessage("UpdateGrips");
                    foreach (var hand in new[] { left, right })
                    {
                        var screen = cam.WorldToViewportPoint(hand.position);
                        Assert.AreEqual(hand == left ? .23f : .77f, screen.x, .01f);
                        Assert.AreEqual(.225f, screen.y, .01f);
                        Assert.AreEqual(.54f, screen.z, .01f);
                        Assert.Less(Vector3.Distance(hand.position, hand.Find("Near-Far Interactor").position), .01f);
                    }
                    var first = right.position;
                    right.localPosition += Vector3.up * .02f;
                    controller.SendMessage("UpdateGrips");
                    Assert.AreEqual(.02f, Vector3.Distance(first, right.position), .002f);
                    yield return null;
                    yield return null;
                    Assert.AreEqual(0f, cam.transform.position.x, .02f);
                    Assert.AreEqual(0f, cam.transform.position.y, .02f);
                    Assert.AreEqual(entrance, cam.transform.position.z, .02f);
                    Assert.Greater(Vector3.Dot(cam.transform.forward, Vector3.forward), .95f);
                    Assert.IsTrue(quest.gameObject.activeInHierarchy);
                    Assert.IsTrue(panel.Find("ExperimentPage").gameObject.activeInHierarchy);
                    Assert.IsFalse(reset.gameObject.activeInHierarchy);
                    Assert.IsFalse(env.Find("InfoBubble").gameObject.activeSelf);
                    Assert.Less(cam.WorldToViewportPoint(quest.position).x, .5f);
                    Assert.Greater(cam.WorldToViewportPoint(panel.position).x, .5f);
                    Assert.AreEqual(1.5f, slider.value, .01f);
                    Assert.AreEqual(volume, AudioListener.volume);
                    Assert.AreEqual("q_plaque", PlayerPrefs.GetString(key));
                }
            }
            finally
            {
                if (had) PlayerPrefs.SetString(key, previous);
                else PlayerPrefs.DeleteKey(key);
            }
        }

        [UnityTest]
        public IEnumerator Presentation_PortalAndPanelTargetsRemainAccessible()
        {
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            var guide = GameObject.Find("TaskPanel").transform;
            Assert.IsFalse(guide.Find("TriggerBadge").GetComponent<Image>().raycastTarget);
            var volume = guide.Find("VolumeSlider");
            Assert.IsTrue(volume.Find("Background").GetComponent<Image>().raycastTarget);
            Assert.IsFalse(volume.Find("Rail").GetComponent<Image>().raycastTarget);
            var portal = GameObject.Find("ArteryEntrance");
            Assert.IsTrue(portal.GetComponent<Collider>().enabled);
            Assert.IsTrue(portal.GetComponent<XRSimpleInteractable>().isActiveAndEnabled);
            var block = new MaterialPropertyBlock();
            var renderer = portal.GetComponent<MeshRenderer>();
            Assert.IsTrue(renderer.sharedMaterial.HasProperty("_Portal"));
            renderer.GetPropertyBlock(block);
            Assert.AreEqual(1f, block.GetFloat("_Portal"));

            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;
            var vessel = GameObject.Find("VesselEnvironment").transform;
            var panel = vessel.Find("ArteryPanel");
            Assert.IsFalse(vessel.Find("QuestPanel/ProgressTrack/Completion").GetComponent<Image>().raycastTarget);
            Assert.IsFalse(panel.Find("ExperimentPage/ExerciseSlider/Rail").GetComponent<Image>().raycastTarget);
            Assert.AreNotEqual(panel.Find("ExperimentTab").GetComponent<Button>().image.color,
                               panel.Find("SettingsTab").GetComponent<Button>().image.color);
            var layer = GameObject.Find("Endothelium").GetComponent<MeshRenderer>();
            Assert.AreEqual("Custom/VesselWss", layer.sharedMaterial.shader.name);
        }

        [UnityTest]
        public IEnumerator VesselReport_GraphOpensBesideResultsOnlyOnPress()
        {
            const string quests = "ve.completedQuests", mastered = "ve.masteredNodes", score = "ve.challenge";
            bool hadQuests = PlayerPrefs.HasKey(quests), hadMastered = PlayerPrefs.HasKey(mastered);
            bool hadScore = PlayerPrefs.HasKey(score);
            string oldQuests = PlayerPrefs.GetString(quests), oldMastered = PlayerPrefs.GetString(mastered);
            int oldScore = PlayerPrefs.GetInt(score);
            try
            {
                PlayerPrefs.DeleteKey(quests);
                PlayerPrefs.DeleteKey(mastered);
                PlayerPrefs.DeleteKey(score);
                SceneManager.LoadScene("VesselMicroWorld");
                yield return null;
                yield return null;
                yield return null;
                var vessel = GameObject.Find("VesselEnvironment").transform;
                var report = (RectTransform)vessel.Find("ReportPanel");
                var challenge = vessel.Find("ChallengePanel");
                // 兼容旧存档中的纯任务编号、重复实体和已删除知识点。
                var system = GameObject.Find("QuestSystem");
                foreach (var id in new[] { "q_plaque", "plaque", "q_ldl", "q_pcsk9", "q_demo", "q_exercise", "legacy_unknown" })
                    system.SendMessage("AddMastered", id);
                GameObject.Find("QuestFlow").SendMessage("BeginChallengeSequence");
                var answers = new[] { 1, 0, 1 };
                for (int index = 0; index < answers.Length; index++)
                {
                    Assert.IsTrue(challenge.gameObject.activeInHierarchy);
                    Assert.IsFalse(report.gameObject.activeSelf);
                    challenge.Find("Option" + answers[index]).GetComponent<Button>().onClick.Invoke();
                    var next = challenge.Find("Next").GetComponent<Button>();
                    Assert.IsTrue(next.isActiveAndEnabled);
                    var label = next.transform.Find("Label").GetComponent<MaskableGraphic>();
                    Assert.AreEqual(index == answers.Length - 1 ? "查看学习报告" : "下一题 →",
                        label.GetType().GetProperty("text").GetValue(label));
                    next.onClick.Invoke();
                }
                yield return null;
                yield return null;
                Assert.IsFalse(challenge.gameObject.activeSelf);
                Assert.IsTrue(report.gameObject.activeInHierarchy);
                Assert.IsNull(report.Find("GraphRoot"));
                Assert.IsNull(GameObject.Find("GraphRoot"));
                Assert.AreEqual(33, PlayerPrefs.GetInt(score));
                Canvas.ForceUpdateCanvases();
                var review = report.Find("MasteredLine").GetComponent<TMP_Text>();
                var summary = review.text;
                StringAssert.DoesNotContain("_", summary);
                foreach (var term in new[] { "LDL（低密度脂蛋白）", "LDL-C（低密度脂蛋白胆固醇）", "ApoB（载脂蛋白 B）",
                    "PCSK9（前蛋白转化酶", "LDL 受体", "泡沫细胞", "运动生理实验" })
                    StringAssert.Contains(term, summary);
                Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(summary.Split('\n')[0], "斑块").Count);
                var bounds = review.textBounds;
                Assert.GreaterOrEqual(review.fontSize, 22f);
                Assert.IsFalse(review.isTextTruncated);
                Assert.Greater(bounds.size.y, 0f);
                Assert.LessOrEqual(bounds.size.y, review.rectTransform.rect.height + 1f);
                Assert.LessOrEqual(bounds.size.x, review.rectTransform.rect.width + 1f);
                var camera = report.GetComponent<TrackedDeviceGraphicRaycaster>().eventCamera;
                var toggle = report.Find("GraphToggle").GetComponent<Button>();
                Vector3 View(Transform target) => camera.transform.InverseTransformPoint(target.position);
                void CheckVisible(RectTransform card)
                {
                    var corners = new Vector3[4];
                    card.GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        var point = camera.WorldToViewportPoint(corner);
                        Assert.That(point.x, Is.InRange(.01f, .99f), card.name);
                        Assert.That(point.y, Is.InRange(.01f, .99f), card.name);
                    }
                }
                Assert.AreEqual(0f, View(report).x, 0.01f);
                CheckVisible(report);
                float soloScale = report.localScale.x;
                Assert.Greater(review.rectTransform.offsetMin.y, ((RectTransform)toggle.transform).offsetMax.y);
                void Press()
                {
                    Canvas.ForceUpdateCanvases();
                    var hand = camera.transform.TransformPoint(0.18f, -0.2f, 0.25f);
                    var target = toggle.transform.position;
                    var events = EventSystem.current;
                    var pointer = new TrackedDeviceEventData(events)
                    {
                        pointerId = -100, button = PointerEventData.InputButton.Left, layerMask = ~0,
                        rayPoints = new List<Vector3> { hand, target + (target - hand).normalized * 0.1f }
                    };
                    var hits = new List<RaycastResult>();
                    events.RaycastAll(pointer, hits);
                    Assert.IsNotEmpty(hits);
                    Assert.AreSame(toggle.gameObject, hits[0].gameObject);
                    pointer.pointerCurrentRaycast = hits[0];
                    pointer.position = hits[0].screenPosition;
                    var pressed = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
                    ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
                }
                Press();
                yield return null;
                var graph = (RectTransform)report.Find("GraphRoot");
                Assert.IsTrue(graph.gameObject.activeInHierarchy);
                Assert.Less(View(report).x, 0f);
                Assert.AreEqual(-View(report).x, View(graph).x, 0.01f);
                Assert.AreEqual(View(report).z, View(graph).z, 0.01f);
                Assert.Greater(graph.anchoredPosition.x, report.rect.width);
                CheckVisible(report);
                CheckVisible(graph);
                Assert.AreEqual(report.rect.size, graph.rect.size);
                Assert.AreEqual("知识图谱", graph.Find("GraphTitle").GetComponent<TMP_Text>().text);
                Assert.AreEqual("蓝色节点表示已探索", graph.Find("Legend").GetComponent<TMP_Text>().text);
                var captions = new List<Rect>();
                foreach (var label in graph.GetComponentsInChildren<TMP_Text>())
                {
                    label.ForceMeshUpdate();
                    Assert.AreSame(review.font, label.font, label.name);
                    Assert.IsFalse(label.isTextTruncated, label.name);
                    Assert.AreEqual(label.text.Length, label.textInfo.characterCount, label.name);
                    for (int i = 0; i < label.text.Length; i++)
                        Assert.AreEqual(label.text[i], label.textInfo.characterInfo[i].character, label.name);
                    Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 1f, label.name);
                    var box = label.rectTransform.rect;
                    box.center += label.rectTransform.anchoredPosition;
                    Assert.IsTrue(graph.rect.Contains(box.min) && graph.rect.Contains(box.max), label.name);
                    foreach (var other in captions) Assert.IsFalse(box.Overlaps(other), label.name);
                    captions.Add(box);
                }
                Assert.AreEqual(16, captions.Count, "Title, legend, six entities, eight concepts");
                Assert.NotNull(graph.Find("node_ldl_particle"));
                Assert.AreEqual(new Color32(132, 216, 255, 255), (Color32)graph.Find("label_ldl_particle").GetComponent<Graphic>().color);
                Assert.NotNull(graph.Find("label_LDL_C"));
                Assert.NotNull(graph.Find("edge_0_ldl_particle_APOB"));
                foreach (var image in graph.GetComponentsInChildren<Image>()) Assert.IsFalse(image.raycastTarget);
                Assert.IsTrue(report.Find("Return").GetComponent<Button>().isActiveAndEnabled);
                Assert.IsTrue(report.Find("Restart").GetComponent<Button>().isActiveAndEnabled);
                Press();
                yield return null;
                Assert.IsFalse(graph.gameObject.activeSelf);
                Assert.AreEqual(0f, View(report).x, 0.01f);
                Assert.AreEqual(soloScale, report.localScale.x, .00001f);
                Press();
                yield return null;
                Assert.AreSame(graph, report.Find("GraphRoot"));
                Assert.IsTrue(graph.gameObject.activeSelf);
                Assert.AreEqual(33, PlayerPrefs.GetInt(score));
            }
            finally
            {
                if (hadQuests) PlayerPrefs.SetString(quests, oldQuests); else PlayerPrefs.DeleteKey(quests);
                if (hadMastered) PlayerPrefs.SetString(mastered, oldMastered); else PlayerPrefs.DeleteKey(mastered);
                if (hadScore) PlayerPrefs.SetInt(score, oldScore); else PlayerPrefs.DeleteKey(score);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator VesselTabs_EmulatorRightTriggerAndGripUseInitialHit()
        {
            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var hand = rig.CameraFloorOffsetObject.transform.Find("Right Controller");
            var panel = GameObject.Find("VesselEnvironment").transform.Find("ArteryPanel");
            panel.gameObject.SetActive(true);
            var type = System.Type.GetType("VesselExplorer.Core.EmulatorControllerView, Assembly-CSharp", true);
            var emulator = (Behaviour)rig.gameObject.AddComponent(type);
            yield return null;
            Canvas.ForceUpdateCanvases();
            hand.gameObject.SetActive(false);
            hand.gameObject.SetActive(true);
            var ray = hand.GetComponentInChildren<NearFarInteractor>(true);
            Assert.IsTrue(ray.isActiveAndEnabled);
            var trigger = ray.uiPressInput;
            var grip = ray.selectInput;
            trigger.inputSourceMode = grip.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            void InputAt(string path, float u, bool o)
            {
                var origin = ray.curveOrigin;
                origin.position = rig.Camera.transform.TransformPoint(0.2f, -0.2f, 0.25f);
                origin.LookAt(panel.Find(path));
                trigger.manualPerformed = false; // Analog-only trigger from the emulator.
                trigger.manualValue = u;
                grip.manualPerformed = o;
                grip.manualValue = o ? 1f : 0f;
                emulator.SendMessage("LateUpdate");
            }
            int controls = 0, settings = 0;
            panel.Find("ControlsTab").GetComponent<Button>().onClick.AddListener(() => ++controls);
            panel.Find("SettingsTab").GetComponent<Button>().onClick.AddListener(() => ++settings);
            InputAt("ControlsTab", 0f, false);
            InputAt("ExperimentPage/FlowSpeedSlider", 1f, false);
            InputAt("ControlsTab", 1f, false);
            Assert.AreEqual(0, controls, "Dragging over a tab should not switch pages");
            InputAt("ControlsTab", 0f, false);
            InputAt("ControlsTab", 0.8f, false);
            Assert.AreEqual(1, controls);
            Assert.IsTrue(panel.Find("ControlsPage").gameObject.activeInHierarchy);
            InputAt("SettingsTab", 0.8f, false);
            Assert.AreEqual(0, settings);
            InputAt("SettingsTab", 0f, false);
            InputAt("SettingsTab", 0f, true);
            Assert.IsTrue(panel.Find("SettingsPage").gameObject.activeInHierarchy);
            InputAt("SettingsTab", 0f, true);
            Assert.AreEqual(1, settings);
            InputAt("SettingsTab", 0f, false);
            InputAt("ExperimentTab", 0f, true);
            Assert.IsTrue(panel.Find("ExperimentPage").gameObject.activeInHierarchy);
            InputAt("ExperimentTab", 0f, false);
        }

        [UnityTest]
        public IEnumerator VesselTabs_TrackedRayPressChangesPageBeforeRelease()
        {
            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;
            var panel = GameObject.Find("VesselEnvironment").transform.Find("ArteryPanel");
            panel.gameObject.SetActive(true);
            yield return null;
            Canvas.ForceUpdateCanvases();

            var camera = panel.GetComponent<TrackedDeviceGraphicRaycaster>().eventCamera;
            var hand = camera.transform.TransformPoint(0.21f, -0.25f, 0.28f);
            var events = EventSystem.current;
            var data = new TrackedDeviceEventData(events)
            {
                pointerId = -100, button = PointerEventData.InputButton.Left, layerMask = ~0,
                rayPoints = new List<Vector3> { hand, hand }
            };
            var hits = new List<RaycastResult>();
            GameObject Aim(Transform target, float x = 0f, float y = 0f)
            {
                var point = target.TransformPoint(x, y, 0f);
                data.rayPoints[1] = point + (point - hand).normalized * 0.1f;
                events.RaycastAll(data, hits);
                Assert.IsNotEmpty(hits, $"Ray missed {target.name} at {x}, {y}");
                data.pointerCurrentRaycast = hits[0];
                data.position = hits[0].screenPosition;
                return hits[0].gameObject;
            }
            var names = new[] { "Experiment", "Controls", "Settings" };
            void CheckPage(string name)
            {
                foreach (var page in names)
                    Assert.AreEqual(name == page, panel.Find(page + "Page").gameObject.activeInHierarchy, page);
            }
            CheckPage("Experiment");
            Assert.AreEqual(panel.Find("ReturnToLab").gameObject, Aim(panel.Find("ReturnToLab")));
            var slider = panel.Find("ExperimentPage/FlowSpeedSlider");
            Assert.AreEqual(slider.gameObject, ExecuteEvents.GetEventHandler<IDragHandler>(Aim(slider)));
            foreach (var name in new[] { "Controls", "Settings", "Experiment" })
            {
                var tab = panel.Find(name + "Tab").GetComponent<Button>();
                Assert.AreEqual(tab.gameObject, Aim(tab.transform, 100f, 35f));
                Assert.AreEqual(tab.gameObject, Aim(tab.transform, -100f, -35f));
                var hit = Aim(tab.transform);
                Assert.AreEqual(tab.gameObject, hit);
                int clicks = 0;
                tab.onClick.AddListener(() => ++clicks);
                data.eligibleForClick = true;
                data.pointerPressRaycast = data.pointerCurrentRaycast;
                var pressed = ExecuteEvents.ExecuteHierarchy(hit, data, ExecuteEvents.pointerDownHandler);
                Assert.AreEqual(tab.gameObject, pressed);
                CheckPage(name);
                Assert.IsFalse(data.eligibleForClick, "XR release must not send another click");
                // Simulate moving the controller across the strip while releasing.
                Aim(panel.Find(name == "Settings" ? "ControlsTab" : "SettingsTab"));
                ExecuteEvents.Execute(pressed, data, ExecuteEvents.pointerUpHandler);
                Assert.AreEqual(1, clicks);
                yield return null;
                CheckPage(name);
            }
            var disabled = panel.Find("SettingsTab").GetComponent<Button>();
            disabled.interactable = false;
            ExecuteEvents.ExecuteHierarchy(Aim(disabled.transform), data, ExecuteEvents.pointerDownHandler);
            CheckPage("Experiment");
        }

        [UnityTest]
        public IEnumerator VesselPages_OnlyOneVisible_ExerciseAcceptsDrag()
        {
            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;
            var vessel = GameObject.Find("VesselEnvironment").transform;
            var panel = vessel.Find("ArteryPanel");
            Assert.IsNull(vessel.Find("SettingsPanel"));
            panel.gameObject.SetActive(true);
            var experiment = panel.Find("ExperimentPage").gameObject;
            var controls = panel.Find("ControlsPage").gameObject;
            var settings = panel.Find("SettingsPage").gameObject;
            Assert.IsTrue(experiment.activeSelf && !controls.activeSelf && !settings.activeSelf);
            panel.Find("SettingsTab").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(settings.activeSelf && !experiment.activeSelf && !controls.activeSelf);
            var volume = settings.transform.Find("VolumeSlider").GetComponent<Slider>();
            float originalVolume = volume.value;
            panel.Find("ControlsTab").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(controls.activeSelf && !experiment.activeSelf && !settings.activeSelf);
            panel.Find("ExperimentTab").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(experiment.activeSelf && !settings.activeSelf && !controls.activeSelf);
            // The canvas is serialized at z=0 behind the spawned rig. Its first
            // LateUpdate assigns the screen corner. Rebuilding the layout alone
            // does not move the world-space canvas.
            yield return null;
            Canvas.ForceUpdateCanvases();

            var slider = experiment.transform.Find("ExerciseSlider").GetComponent<Slider>();
            var track = (RectTransform)slider.handleRect.parent;
            var hit = slider.transform.Find("Background").GetComponent<Image>();
            Assert.IsTrue(hit.raycastTarget && slider.IsInteractable() && !slider.wholeNumbers);
            var raycaster = panel.GetComponent<BaseRaycaster>();
            var cam = raycaster.eventCamera;
            Assert.NotNull(cam);
            RaycastResult Point(float fraction)
            {
                var rect = track.rect;
                var world = track.TransformPoint(new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, fraction), rect.center.y));
                var view = cam.WorldToViewportPoint(world);
                Assert.Greater(view.z, cam.nearClipPlane, $"Slider behind camera at {view:F3}");
                Assert.That(view.x, Is.InRange(0f, 1f), $"Slider outside viewport at {view:F3}");
                Assert.That(view.y, Is.InRange(0f, 1f), $"Slider outside viewport at {view:F3}");
                Vector2 screen = cam.WorldToScreenPoint(world);
                Assert.IsTrue(RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out var local),
                    $"No intersection with slider at {screen:F2}");
                Assert.AreEqual(fraction, Mathf.InverseLerp(rect.xMin, rect.xMax, local.x), 0.005f,
                    $"Projection mismatch at {view:F3}, screen={screen:F2}, local={local:F2}");
                return new RaycastResult { gameObject = hit.gameObject, module = raycaster, worldPosition = world,
                    screenPosition = screen, distance = Vector3.Distance(cam.transform.position, world) };
            }
            var press = Point(0f);
            var drag = Point(0.4f);
            var pointer = new TrackedDeviceEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left, position = press.screenPosition,
                pressPosition = press.screenPosition,
                pointerPressRaycast = press, pointerCurrentRaycast = press
            };
            var target = ExecuteEvents.ExecuteHierarchy(hit.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            Assert.AreEqual(slider.gameObject, target);
            pointer.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject);
            Assert.AreEqual(target, pointer.pointerDrag);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.initializePotentialDrag);
            pointer.pointerCurrentRaycast = drag;
            pointer.delta = drag.screenPosition - press.screenPosition;
            pointer.position = drag.screenPosition;
            pointer.dragging = true;
            Assert.IsTrue(ExecuteEvents.Execute(target, pointer, ExecuteEvents.dragHandler));
            Assert.AreEqual(0.4f, slider.value, 0.015f,
                $"Slider did not follow drag {press.screenPosition:F2} to {drag.screenPosition:F2}");
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerUpHandler);
            yield return null;
            Assert.AreEqual(0.4f, slider.value, 0.015f, "Exercise value reset after releasing the trigger");
            Assert.AreEqual(originalVolume, volume.value);
        }

        [UnityTest]
        public IEnumerator VesselView_FloatsThroughTrackingAndTeleportResets()
        {
            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;
            yield return null;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var root = rig.Origin.transform;
            var space = rig.CameraFloorOffsetObject.transform;
            var eye = rig.Camera.transform;
            var floor = GameObject.Find("TubeFloor").GetComponent<BoxCollider>().bounds;
            Assert.IsFalse(root.GetComponentInChildren<GravityProvider>(true).useGravity);

            space.localPosition += Vector3.up * (1.55f - rig.CameraInOriginSpaceHeight);
            yield return null;
            space.localPosition -= Vector3.up * rig.CameraInOriginSpaceHeight;
            yield return null;
            Assert.AreEqual(0f, eye.position.y, 0.02f, "Zero-height tracking must be on axis");
            Assert.AreEqual(0f, rig.CameraInOriginSpaceHeight, 0.02f, "Tracking space was overwritten");
            space.localPosition += Vector3.up * 1.55f;
            yield return null;
            Assert.AreEqual(0f, eye.position.y, 0.02f, "Restored tracking must not double the lift");
            space.localPosition -= Vector3.up * 0.15f;
            yield return null;
            Assert.AreEqual(0f, eye.position.y, 0.002f, "View must stay on the central plane");
            Assert.AreEqual(1.40f, rig.CameraInOriginSpaceHeight, 0.02f);
            root.position += new Vector3(0.2f, 0.35f, 2f);
            Vector3 expected = eye.position;
            yield return null;
            Assert.AreEqual(expected.x, eye.position.x, 0.01f);
            Assert.AreEqual(expected.z, eye.position.z, 0.01f);
            Assert.AreEqual(0f, eye.position.y, 0.002f);

            root.position = new Vector3(0f, floor.max.y, 26f);
            yield return null;
            Assert.AreEqual(0f, eye.position.y, 0.002f);
            Assert.AreEqual(26f, root.position.z, 0.02f);
            root.position += new Vector3(4f, -8f, 60f);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(eye.position.z, Is.InRange(1f, 59.001f));
            Assert.LessOrEqual(new Vector2(eye.position.x, eye.position.y).magnitude, 0.851f);
            Assert.AreEqual(0f, eye.position.y, 0.002f);
            Assert.Greater(eye.position.y - floor.max.y, 2f);
            GameObject.Find("VesselEnvironment").SendMessage("ResetView");
            yield return null;
            Assert.AreEqual(0f, eye.position.y, 0.002f);
            Assert.AreEqual(0f, eye.position.x, 0.01f);
            SceneManager.LoadScene("MedicalLab");
            yield return null;
            Assert.IsTrue(Object.FindFirstObjectByType<XROrigin>().GetComponentInChildren<GravityProvider>(true).useGravity);
        }

        [UnityTest]
        public IEnumerator VesselView_PanelsClearNarrowLumenAndEndCap()
        {
            SceneManager.LoadScene("VesselMicroWorld");
            yield return null;
            var rig = Object.FindFirstObjectByType<XROrigin>();
            var eye = rig.Camera.transform;
            var root = rig.Origin.transform;
            var vessel = GameObject.Find("VesselEnvironment").transform;
            var right = (RectTransform)vessel.Find("ArteryPanel");
            var left = (RectTransform)vessel.Find("QuestPanel");
            left.gameObject.SetActive(true);
            right.gameObject.SetActive(true);
            float Depth(RectTransform panel) => Vector3.Dot(panel.position - eye.position, panel.forward);
            yield return null;
            Assert.AreEqual(1.4f, Depth(right), 0.01f);
            Assert.AreEqual(Depth(right), Depth(left), 0.001f);
            float angularWidth = right.rect.width * right.lossyScale.x / Depth(right);
            Assert.LessOrEqual(angularWidth, 0.441f);
            float xRight = Vector3.Dot(right.position - eye.position, right.right) / Depth(right);
            float xLeft = Vector3.Dot(left.position - eye.position, left.right) / Depth(left);
            Assert.That(xRight, Is.InRange(0.01f, 0.301f));
            Assert.AreEqual(-xRight, xLeft, 0.001f);
            Assert.Greater(xRight - angularWidth * 0.5f, 0f);
            right.Find("ExperimentPage/LumenSlider").GetComponent<Slider>().value = 0.6f;
            root.position += new Vector3(2f, -5f, 80f);
            yield return null;
            Assert.Less(Depth(right), 1.39f);
            Assert.AreEqual(angularWidth, right.rect.width * right.lossyScale.x / Depth(right), 0.001f);
            var corners = new Vector3[4];
            foreach (var panel in new[] { left, right })
            {
                Assert.Greater(Depth(panel), 0.65f);
                panel.GetWorldCorners(corners);
                foreach (var p in corners)
                {
                    Assert.That(p.z, Is.InRange(0.09f, 59.91f));
                    Assert.Less(new Vector2(p.x, p.y).magnitude, 1.30f);
                }
            }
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
            Assert.NotNull(GameObject.Find("TubeFloor"), "backup floor collider inside the vessel");
            var floor = GameObject.Find("TubeFloor").GetComponent<BoxCollider>().bounds;
            var inner = GameObject.Find("Endothelium").GetComponent<MeshRenderer>().bounds;
            foreach (var name in new[] { "InletStop", "OutletStop" })
            {
                var barrier = GameObject.Find(name).GetComponent<BoxCollider>();
                Assert.IsTrue(barrier.enabled && !barrier.isTrigger);
                Assert.LessOrEqual(barrier.bounds.min.y, floor.min.y);
                Assert.GreaterOrEqual(barrier.bounds.size.x, inner.size.x * 1.4f);
                if (name == "InletStop") Assert.AreEqual(floor.min.z, barrier.bounds.max.z, 0.001f);
                else Assert.AreEqual(floor.max.z, barrier.bounds.min.z, 0.001f);
            }
            Assert.NotNull(GameObject.Find("TutorNPC"), "AI tutor NPC");
            Assert.NotNull(GameObject.Find("QuestSystem"), "quest/challenge/score managers");
            // Structure checks stay name-based: this assembly cannot reference Assembly-CSharp.
        }
    }
}
