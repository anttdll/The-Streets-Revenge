using UnityEngine;

public class SpriteFrameAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private float frameTime = 0.12f;

    private Sprite[] current;
    private float timer;
    private int frame;

    private void Awake()
    {
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        current = idleFrames;
    }

    public void PlayWalk() => Set(walkFrames);
    public void PlayIdle() => Set(idleFrames);

    private void Set(Sprite[] frames)
    {
        if (current == frames || frames == null || frames.Length == 0) return;
        current = frames;
        frame = 0;
        timer = 0;
        sr.sprite = current[0];
    }

    private void Update()
    {
        if (current == null || current.Length == 0) return;

        timer += Time.deltaTime;
        if (timer >= frameTime)
        {
            timer = 0;
            frame = (frame + 1) % current.Length;
            sr.sprite = current[frame];
        }
    }
}