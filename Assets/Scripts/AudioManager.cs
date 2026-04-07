using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    public AudioSource bgmSource;
    public AudioSource seSource;
    public AudioClip bgmClip;
    public AudioClip shutterSE;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        if (bgmClip != null)
        {
            bgmClip.LoadAudioData();
        }
    }

    void Start()
    {
        bgmSource.clip = bgmClip;
    }

    public void PlayBGM()
    {
        if (bgmSource.isPlaying)
            return;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    public void PlaySE(AudioClip clip)
    {
        seSource.PlayOneShot(clip);
    }
}