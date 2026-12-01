using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class VideoManager : MonoBehaviour
{
    [Header("Two players, each with its OWN Render Texture")]
    public VideoPlayer playerA;
    public VideoPlayer playerB;
    public RawImage imageA;      // shows playerA's texture
    public RawImage imageB;      // shows playerB's texture (above A in the hierarchy)
    public RawImage stillImage;  // above both, for photo idles

    VideoPlayer current, next;
    RawImage currentImage, nextImage;
    Coroutine routine;
    VideoPlayer handlerPlayer;
    VideoPlayer.EventHandler pendingHandler;

    [System.Serializable]
    public class ClipSound
    {
        public VideoClip clip;       // which clip triggers it
        public AudioClip sound;      // what plays
        public float delay;          // seconds after the clip appears on screen
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Clip sounds")]
    public AudioSource sfx;          // Output: SFX group, Play On Awake off, Spatial Blend 0
    public List<ClipSound> clipSounds = new List<ClipSound>();

    readonly List<Coroutine> pendingSounds = new List<Coroutine>();

    void Awake()
    {
        current = playerA; currentImage = imageA;
        next = playerB; nextImage = imageB;

        playerA.playOnAwake = false;
        playerB.playOnAwake = false;

        imageA.enabled = true;
        imageB.enabled = false;
        if (stillImage != null) stillImage.gameObject.SetActive(false);
    }

    public void Play(VideoClip clip, bool loop = false, Action onFinished = null)
    {
        CancelSounds();
        if (routine != null) StopCoroutine(routine);
        ClearPendingHandler();
        routine = StartCoroutine(PlayRoutine(clip, loop, onFinished));
    }

    public void ShowStill(Texture2D tex)
    {
        if (routine != null) StopCoroutine(routine);
        ClearPendingHandler();
        playerA.Stop();
        playerB.Stop();
        stillImage.texture = tex;
        stillImage.gameObject.SetActive(true);
    }

    IEnumerator PlayRoutine(VideoClip clip, bool loop, Action onFinished)
    {
        next.Stop();
        next.clip = clip;
        next.isLooping = loop;
        next.Prepare();
        while (!next.isPrepared) yield return null;

        next.Play();
        yield return null;                    // let the first frame render

        nextImage.enabled = true;             // show the new clip
        currentImage.enabled = false;         // hide the old one
        if (stillImage != null) stillImage.gameObject.SetActive(false);
        TriggerSounds(clip);
        current.Stop();

        (current, next) = (next, current);
        (currentImage, nextImage) = (nextImage, currentImage);

        if (!loop && onFinished != null)
        {
            handlerPlayer = current;
            pendingHandler = vp => { ClearPendingHandler(); onFinished(); };
            current.loopPointReached += pendingHandler;
        }
        routine = null;
    }

    void ClearPendingHandler()
    {
        if (handlerPlayer != null && pendingHandler != null)
            handlerPlayer.loopPointReached -= pendingHandler;
        handlerPlayer = null;
        pendingHandler = null;
    }


    void TriggerSounds(VideoClip clip)
    {
        foreach (var cs in clipSounds)
            if (cs.clip == clip && cs.sound != null)
                pendingSounds.Add(StartCoroutine(PlaySound(cs)));
    }

    IEnumerator PlaySound(ClipSound cs)
    {
        if (cs.delay > 0f) yield return new WaitForSeconds(cs.delay);
        sfx.PlayOneShot(cs.sound, cs.volume);
    }

    void CancelSounds()
    {
        foreach (var c in pendingSounds) if (c != null) StopCoroutine(c);
        pendingSounds.Clear();
    }
}