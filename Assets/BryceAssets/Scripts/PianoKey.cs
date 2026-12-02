using UnityEngine;

public class PianoKey : MonoBehaviour
{
    AudioSource sound;
    public string note;
    void Awake()
    {
        sound = GetComponent<AudioSource>();
    }

    public void Hit()
    {
        sound.Play();
        Game.Instance.GetLevel().inputNote(LoadSong.ParseNote(note));
    }

    public AudioSource GetSound()
    {
        return sound;
    }
}
