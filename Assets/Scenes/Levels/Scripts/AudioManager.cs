using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Volumes")]
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    public float fadeTime = 1f;

    [Header("Efeitos")]
    public AudioClip heartSound;
    public AudioClip[] damageSounds;
    [Range(0f, 0.3f)] public float damagePitchVariation = 0.08f;
    public float damageSoundCooldown = 0.1f;

    private int lastDamageIndex = -1;
    private AudioSource musicA, musicB, sfx, active;
    private AudioClip currentClip;
    private Coroutine fade;
    private float lastDamageTime = -10f;

    public static AudioClip LevelMusic { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicVolume = PlayerPrefs.GetFloat("musicVolume", musicVolume);
        sfxVolume = PlayerPrefs.GetFloat("sfxVolume", sfxVolume);

        musicA = CreateSource(true);
        musicB = CreateSource(true);
        sfx = CreateSource(false);
        active = musicA;
    }

    private AudioSource CreateSource(bool loop)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        return s;
    }

    // Fora de fades, a música sempre fica no volume do slider
    private void Update()
    {
        if (fade == null && active != null && active.isPlaying)
            active.volume = musicVolume;
    }

    // ---------------- MÚSICA ----------------
    public static void PlayMusic(AudioClip clip)
    {
        if (Instance == null || clip == null) return;
        Instance.SwitchMusic(clip);
    }

    public static void StopMusic()
    {
        if (Instance == null) return;
        Instance.currentClip = null;
        if (Instance.fade != null) Instance.StopCoroutine(Instance.fade);
        Instance.fade = Instance.StartCoroutine(Instance.FadeOut(Instance.active));
    }

    public static void PlayLevelMusic(AudioClip clip)
    {
        LevelMusic = clip;

        if (clip == null) StopMusic();
        else PlayMusic(clip);
    }

    public static void ReturnToLevelMusic()
    {
        PlayMusic(LevelMusic);
    }

    private void SwitchMusic(AudioClip clip)
    {
        if (clip == currentClip) return;
        currentClip = clip;

        AudioSource next = (active == musicA) ? musicB : musicA;
        next.clip = clip;
        next.volume = 0f;
        next.Play();

        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Crossfade(active, next));
        active = next;
    }

    private IEnumerator Crossfade(AudioSource from, AudioSource to)
    {
        float duration = Mathf.Max(0.01f, fadeTime);
        float startVolume = from.volume;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            to.volume = k * musicVolume;
            from.volume = startVolume * (1f - k);
            yield return null;
        }

        to.volume = musicVolume;
        from.volume = 0f;
        from.Stop();
        fade = null;
    }

    private IEnumerator FadeOut(AudioSource source)
    {
        float duration = Mathf.Max(0.01f, fadeTime);
        float startVolume = source.volume;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            source.volume = startVolume * (1f - t / duration);
            yield return null;
        }

        source.volume = 0f;
        source.Stop();
        fade = null;
    }

    // ---------------- VOLUME ----------------
    public static float MusicVolume =>
        Instance != null ? Instance.musicVolume : PlayerPrefs.GetFloat("musicVolume", 0.5f);

    public static float SfxVolume =>
        Instance != null ? Instance.sfxVolume : PlayerPrefs.GetFloat("sfxVolume", 1f);

    public static void SetMusicVolume(float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("musicVolume", value);

        if (Instance == null)
        {
            Debug.LogWarning("[Audio] SetMusicVolume: não existe AudioManager na cena");
            return;
        }

        Instance.musicVolume = value;

        if (Instance.fade == null && Instance.active != null && Instance.active.isPlaying)
            Instance.active.volume = value;

        Debug.Log("[Audio] música = " + value.ToString("0.00") +
                  " | tocando: " + (Instance.active != null && Instance.active.isPlaying));
    }

    public static void SetSfxVolume(float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("sfxVolume", value);

        if (Instance != null) Instance.sfxVolume = value;
    }

    // ---------------- EFEITOS ----------------
    public static void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (Instance == null || clip == null) return;
        Instance.sfx.PlayOneShot(clip, volume * Instance.sfxVolume);
    }

    // Substitui AudioSource.PlayClipAtPoint, já aplicando o volume dos efeitos
    public static void PlaySFXAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, position, volume * SfxVolume);
    }

    private void PlayWithPitch(AudioClip clip, float variation)
    {
        GameObject temp = new GameObject("TempSFX");
        temp.transform.SetParent(transform);

        AudioSource src = temp.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = sfxVolume;
        src.pitch = 1f + Random.Range(-variation, variation);
        src.Play();

        Destroy(temp, clip.length / Mathf.Abs(src.pitch) + 0.1f);
    }

    public static void PlayHeart()
    {
        if (Instance == null) return;
        PlaySFX(Instance.heartSound);
    }

    public static void PlayDamage()
    {
        if (Instance == null) return;
        if (Instance.damageSounds == null || Instance.damageSounds.Length == 0) return;

        if (Time.unscaledTime - Instance.lastDamageTime < Instance.damageSoundCooldown) return;
        Instance.lastDamageTime = Time.unscaledTime;

        int count = Instance.damageSounds.Length;
        int index = Random.Range(0, count);

        if (count > 1)
        {
            while (index == Instance.lastDamageIndex)
                index = Random.Range(0, count);
        }
        Instance.lastDamageIndex = index;

        AudioClip clip = Instance.damageSounds[index];
        if (clip == null) return;

        Instance.PlayWithPitch(clip, Instance.damagePitchVariation);
    }
}