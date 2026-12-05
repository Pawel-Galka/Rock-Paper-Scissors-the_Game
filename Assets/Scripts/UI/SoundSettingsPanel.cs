using TheRPS.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class SoundSettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private TextMeshProUGUI masterValue;
        [SerializeField] private TextMeshProUGUI musicValue;
        [SerializeField] private TextMeshProUGUI effectsValue;
        [Tooltip("Shortest gap between the preview clicks of the EFFECTS slider.")]
        [SerializeField] private float previewInterval = 0.12f;

        private float nextPreview;

        private void Awake()
        {
            Hook(masterSlider, masterValue, GameAudio.Channel.Master);
            Hook(musicSlider, musicValue, GameAudio.Channel.Music);
            Hook(effectsSlider, effectsValue, GameAudio.Channel.Effects);
        }

        private void OnEnable()
        {
            Show(masterSlider, masterValue, GameAudio.Channel.Master);
            Show(musicSlider, musicValue, GameAudio.Channel.Music);
            Show(effectsSlider, effectsValue, GameAudio.Channel.Effects);
        }

        private void OnDisable() => GameAudio.SaveVolumes();

        private void Hook(Slider slider, TextMeshProUGUI value, GameAudio.Channel channel)
        {
            if (slider == null) return;

            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(v =>
            {
                GameAudio.SetVolume(channel, v);
                SetLabel(value, v);
                if (channel == GameAudio.Channel.Effects && Time.unscaledTime >= nextPreview)
                {
                    nextPreview = Time.unscaledTime + previewInterval;
                    GameAudio.PlayClick();
                }
            });
        }

        private static void Show(Slider slider, TextMeshProUGUI value, GameAudio.Channel channel)
        {
            if (slider == null) return;
            float volume = GameAudio.GetVolume(channel);
            slider.SetValueWithoutNotify(volume);
            SetLabel(value, volume);
        }

        private static void SetLabel(TextMeshProUGUI label, float volume)
        {
            if (label != null) label.text = Mathf.RoundToInt(volume * 100f) + "%";
        }
    }
}
