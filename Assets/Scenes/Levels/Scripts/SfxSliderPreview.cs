using UnityEngine;
using UnityEngine.EventSystems;

public class SfxSliderPreview : MonoBehaviour, IPointerUpHandler
{
    public void OnPointerUp(PointerEventData eventData)
    {
        AudioManager.PlayHeart();
    }
}