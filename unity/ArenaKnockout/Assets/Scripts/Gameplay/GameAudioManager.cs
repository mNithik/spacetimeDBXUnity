using UnityEngine;

namespace ArenaKnockout.Gameplay;

public sealed class GameAudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip koClip;
    [SerializeField] private AudioClip uiClip;

    public void PlayHit() => PlayOneShot(hitClip, 0.6f);
    public void PlayKo() => PlayOneShot(koClip, 1f);
    public void PlayUi() => PlayOneShot(uiClip, 0.5f);

    public void SetStageMusic(AudioClip clip)
    {
        if (musicSource == null || clip == null)
        {
            return;
        }
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
