using UnityEngine;

[RequireComponent(typeof(Room))]
public class RoomMusic : MonoBehaviour
{
    public AudioClip music;   // música desta sala (ex: boss)

    private static RoomMusic active;   // evita uma sala sobrescrever a música de outra
    private Room room;
    private bool wasInside;

    private void Awake()
    {
        room = GetComponent<Room>();
    }

    private void Update()
    {
        if (CameraController.Instance == null) return;

        bool inside = CameraController.Instance.CurrentRoom == room;

        if (inside && !wasInside)
        {
            active = this;
            AudioManager.PlayMusic(music);
        }
        else if (!inside && wasInside)
        {
            // saiu da sala: volta pra música da fase (se outra sala especial não assumiu)
            if (active == this)
            {
                active = null;
                AudioManager.ReturnToLevelMusic();
            }
        }

        wasInside = inside;
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
    }
}