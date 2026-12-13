using UnityEngine;

/// <summary>
/// Coloque em cada cena (fase, menu, game over) com a música daquela cena.
/// </summary>
public class LevelMusic : MonoBehaviour
{
    [SerializeField] private AudioClip music;

    private void Start()
    {
        AudioManager.Instance?.PlayMusic(music);
    }
}
