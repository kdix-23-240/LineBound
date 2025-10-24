using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundEffectManager : MonoBehaviour
{
    public static SoundEffectManager Instance { get; private set; }

    [Header("SEクリップ一覧（Inspectorで登録）")]
    [SerializeField] private AudioClip[] soundEffects;

    private AudioSource audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    /// <summary>
    /// SEをインデックスで再生
    /// </summary>
    public void PlaySE(int index)
    {
        if (soundEffects == null || index < 0 || index >= soundEffects.Length)
        {
            Debug.LogWarning($"SE index {index} is out of range.");
            return;
        }
        audioSource.PlayOneShot(soundEffects[index]);
    }

    /// <summary>
    /// SE名で再生（AudioClip名一致）
    /// </summary>
    public void PlaySE(string clipName)
    {
        if (soundEffects == null) return;
        foreach (var clip in soundEffects)
        {
            if (clip != null && clip.name == clipName)
            {
                audioSource.PlayOneShot(clip);
                return;
            }
        }
        Debug.LogWarning($"SE '{clipName}' not found.");
    }
}
