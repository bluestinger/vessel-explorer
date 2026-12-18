using UnityEngine;

namespace VesselExplorer.Core
{
    /// <summary>Top-level application states mapped 1:1 to scenes (demo.md 场景 0–4).</summary>
    public enum AppState
    {
        Boot,
        Lab,
        ArteryWorld,
        ChallengeRoom,
        Report,
    }

    /// <summary>Published on EventBus whenever the application state changes.</summary>
    public struct AppStateChanged
    {
        public AppState Previous;
        public AppState Current;
    }

    /// <summary>
    /// Global application state machine; persists across scene loads.
    /// Phase 1 drives Boot → Lab only; later phases extend the graph.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public AppState State { get; private set; } = AppState.Boot;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var music = new GameObject("OpeningMusic");
            music.transform.SetParent(transform, false);
            music.AddComponent<OpeningMusic>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Transitions state and publishes AppStateChanged. Returns false if unchanged.</summary>
        public bool SetState(AppState next)
        {
            if (next == State) return false;
            var previous = State;
            State = next;
            EventBus.Publish(new AppStateChanged { Previous = previous, Current = next });
            return true;
        }
    }

    /// <summary>Ensures a persistent GameManager instance exists before any system uses it.</summary>
    public static class CoreSystems
    {
        public static GameManager Ensure()
        {
            if (GameManager.Instance != null) return GameManager.Instance;
            var go = new GameObject("GameSystems");
            return go.AddComponent<GameManager>(); // Awake runs immediately in play mode.
        }
    }

    /// <summary>
    /// Guarantees core systems exist regardless of which scene play starts from
    /// (users may open MedicalLab directly in the Editor and hit Play).
    /// </summary>
    static class GameSystemsAutoInit
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init() => CoreSystems.Ensure();
    }
}
