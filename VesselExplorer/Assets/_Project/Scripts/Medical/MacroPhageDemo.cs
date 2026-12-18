using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VesselExplorer.Core;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// 「演示:LDL 被吞噬」(assets.md 场景2 观察细胞变化): animates the LDL
    /// sample into the macrophage, then swaps to the foam cell and surfaces its
    /// knowledge entry. Auto-restores after a hold so the demo can re-run.
    /// </summary>
    public class MacroPhageDemo : MonoBehaviour
    {
        public Transform ldlSample;
        public Transform macrophage;
        public GameObject foamCell;
        public float moveDuration = 2.5f;
        public float holdDuration = 4f;

        Vector3 _ldlHome;
        bool _running;

        void Start()
        {
            if (ldlSample != null) _ldlHome = ldlSample.position;
        }

        public void RunDemo()
        {
            if (_running || ldlSample == null || macrophage == null || foamCell == null) return;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            _running = true;
            // The demo owns the sample until it returns to the observation point.
            var grab = ldlSample.GetComponent<XRGrabInteractable>();
            if (grab != null) grab.enabled = false;
            foamCell.SetActive(false);
            macrophage.gameObject.SetActive(true);

            // 演示开始即弹出巨噬细胞知识面板: 玩家边看动画边读"会看到什么"(2.5s 后泡沫细胞信号会接管同一面板)。
            EventBus.Publish(new MedicalObjectSelected
            {
                EntityId = "macrophage",
                Position = macrophage.position,
            });

            var start = ldlSample.position;
            var target = macrophage.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / moveDuration)
            {
                ldlSample.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
                ldlSample.localScale = Vector3.one * Mathf.Lerp(1f, 0.12f, t);
                yield return null;
            }
            ldlSample.gameObject.SetActive(false);
            macrophage.gameObject.SetActive(false);
            foamCell.SetActive(true);
            EventBus.Publish(new MedicalObjectSelected
            {
                EntityId = "foam_cell",
                Position = foamCell.transform.position,
            });

            yield return new WaitForSeconds(holdDuration);

            foamCell.SetActive(false);
            macrophage.gameObject.SetActive(true);
            ldlSample.position = _ldlHome;
            ldlSample.localScale = Vector3.one;
            if (grab != null) grab.enabled = true;
            ldlSample.gameObject.SetActive(true);
            _running = false;
        }
    }
}
