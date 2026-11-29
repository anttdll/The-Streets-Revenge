using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    public enum Kind { Music, Sfx }
    public Kind kind;

    private Slider slider;

    private void OnEnable()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        slider.onValueChanged.RemoveListener(OnChanged);
        slider.SetValueWithoutNotify(kind == Kind.Music ? AudioManager.MusicVolume : AudioManager.SfxVolume);
        slider.onValueChanged.AddListener(OnChanged);

        Debug.Log("[VolumeSlider] ligado: " + kind);
    }

    private void OnDisable()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnChanged);
    }

    private void OnChanged(float value)
    {
        if (kind == Kind.Music) AudioManager.SetMusicVolume(value);
        else AudioManager.SetSfxVolume(value);
    }
}