using System;
using System.Collections.Generic;
using BrianRhythm;
using UnityEngine;

public class Piano : MonoBehaviour
{
    public PianoKey[] keys;

    public event Action<int, KeyPress> Pressed;

    const int voiceCount = 24;
    const int voicesPerKey = 2;
    const float minRing = 0.3f;
    const float fadeTime = 0.12f;

    class Voice
    {
        public AudioSource source;
        public int note = -1;
        public Transform hand;
        public float started;
        public bool released;
        public float fadeStart = -1f;
        public float volume;
    }

    readonly List<Voice> voices = new List<Voice>();
    KeyboardRegions keyboard;

    void Start()
    {
        keyboard = transform.root.GetComponentInChildren<KeyboardRegions>();
        if (keyboard == null) keyboard = FindAnyObjectByType<KeyboardRegions>();

        foreach (PianoKey key in keys)
            if (key.GetSound() != null && key.GetSound().clip != null) key.GetSound().clip.LoadAudioData();

        for (int i = 0; i < voiceCount; i++)
        {
            var go = new GameObject("Key Voice");
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.spatialize = true;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 1f;
            source.maxDistance = 20f;
            voices.Add(new Voice { source = source });
        }
    }

    public void Play(int note, Transform hand) => PlayAt(note, hand, null);

    public void PlayAt(int note, Transform hand, Vector3? at)
    {
        if (note < 0 || note >= keys.Length || voices.Count == 0) return;
        AudioSource sample = keys[note].GetSound();
        if (sample == null || sample.clip == null) return;

        Voice oldestOfKey = null;
        int sameKey = 0;
        foreach (Voice v in voices)
        {
            if (v.note != note) continue;
            sameKey++;
            if (oldestOfKey == null || v.started < oldestOfKey.started) oldestOfKey = v;
        }
        if (sameKey >= voicesPerKey && oldestOfKey.fadeStart < 0f) oldestOfKey.fadeStart = Time.time;

        Voice voice = null;
        foreach (Voice v in voices)
        {
            if (v.note < 0) { voice = v; break; }
            if (voice == null || v.started < voice.started) voice = v;
        }

        voice.source.Stop();
        voice.source.clip = sample.clip;
        KeyRegion key = at == null && keyboard != null ? keyboard.Note(note) : null;
        voice.source.transform.position = at ?? (key != null
            ? keyboard.ToWorld(new Vector3(key.center, key.top, (key.front + key.back) / 2f))
            : transform.position);
        voice.volume = sample.volume;
        voice.source.volume = sample.volume;
        voice.source.Play();
        voice.note = note;
        voice.hand = hand;
        voice.started = Time.time;
        voice.released = false;
        voice.fadeStart = -1f;
    }

    public void Release(int note, Transform hand)
    {
        foreach (Voice v in voices)
            if (v.note == note && v.hand == hand) v.released = true;
    }

    public void ReportPress(int note, KeyPress press)
    {
        Pressed?.Invoke(note, press);
    }

    void Update()
    {
        foreach (Voice v in voices)
        {
            if (v.note < 0) continue;
            if (!v.source.isPlaying)
            {
                v.note = -1;
                continue;
            }

            if (v.fadeStart < 0f)
            {
                if (v.released && Time.time - v.started >= minRing) v.fadeStart = Time.time;
                continue;
            }

            float k = 1f - (Time.time - v.fadeStart) / fadeTime;
            if (k <= 0f)
            {
                v.source.Stop();
                v.note = -1;
            }
            else
            {
                v.source.volume = v.volume * k;
            }
        }
    }
}
