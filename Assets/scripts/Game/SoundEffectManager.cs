using UnityEngine;

public class SoundEffectManager : MonoBehaviour
{
   public static SoundEffectManager Instance;

    [SerializeField] private AudioSource soundFXObject;

    private void Awake()
    {
        Instance = this;
    }

    public void PlayFXClip(AudioClip SFX, Transform SpawnTransform, float Volume)
    {

        AudioSource audioSource = Instantiate(soundFXObject, SpawnTransform.position, Quaternion.identity);

        audioSource.clip = SFX;

        audioSource.Play();

        float clipLength = audioSource.clip.length;

        Destroy(audioSource, clipLength);

    }
}
