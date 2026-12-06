using System;
using BrianRhythm;
using UnityEngine;

public class PianoKey : MonoBehaviour
{
    AudioSource sound;
    public string note;
    Piano piano;
    int index;

    void Awake()
    {
        sound = GetComponent<AudioSource>();
        sound.volume = (float)Game.Instance.GetKeyVolume();
        piano = GetComponentInParent<Piano>();
        index = Array.IndexOf(piano.keys, this);
    }

    public void Hit()
    {
        sound.Play();
        // Game.Instance.GetLevel().inputNote(LoadSong.ParseNote(note));
    }

    public void Hit(KeyPress press)
    {
        piano.Play(index, press.hand);
        piano.ReportPress(index, press);
    }

    public void Release(Transform hand)
    {
        piano.Release(index, hand);
    }

    public AudioSource GetSound()
    {
        return sound;
    }
}
