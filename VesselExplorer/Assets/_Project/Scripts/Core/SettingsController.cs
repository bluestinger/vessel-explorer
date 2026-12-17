using UnityEngine;
using UnityEngine.UI;

namespace VesselExplorer.Core
{
    /// <summary>
    /// 设置条 (P1-3): 全局音量(AudioListener.volume) + 退出应用。
    /// 音量持久化到 SaveStore; 启动时恢复。
    /// </summary>
    public class SettingsController : MonoBehaviour
    {
        public Slider volumeSlider;
        public Button quitButton;

        void Start()
        {
            AudioListener.volume = SaveStore.Volume;
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(SaveStore.Volume);
                volumeSlider.onValueChanged.AddListener(v =>
                {
                    AudioListener.volume = v;
                    SaveStore.SaveVolume(v);
                });
            }
            if (quitButton != null)
                quitButton.onClick.AddListener(Application.Quit);
        }
    }
}
