using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class BreakerBox : MonoBehaviour
{
    [Serializable]
    public class TimedSound
    {
        public float time;               // seconds after the reboot starts
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    public SpotNavigator nav;

    [Header("Breakers")]
    public Button[] breakers;            // 11, each over a switch in the footage
    public Image[] glows;                // 11, child glow images (Raycast Target off)
    public Color glowColor = new Color(1f, 0.75f, 0.3f);
    public float pulseSpeed = 2.5f;
    public Vector2 gapBetween = new Vector2(0.4f, 1.2f);
    public float firstGlowDelay = 2f;

    [Header("When the wifi isn't broken")]
    public GameObject okScreen;          // optional label
    public AudioSource voice;
    public AudioClip workingFineLine;

    [Header("Reboot")]
    public float rebootSeconds = 10f;
    public AudioSource heartbeatSlow;    // loop on, Play On Awake off
    public AudioSource heartbeatFast;    // optional, loop on
    public AudioSource hum;              // loop on
    public AudioSource music;            // loop on, can be the Director's Chase Music source
    public float humStart = 0.2f, humEnd = 1f, musicMax = 0.8f;
    public List<TimedSound> timeline = new List<TimedSound>();

    [Header("One-shots")]
    public AudioSource sfx;
    public AudioClip clickClip, wrongClip, doneChime;

    [Header("Events")]
    public UnityEvent onRebootStart;
    public UnityEvent onFixed;

    List<int> order = new List<int>();
    int step;
    bool glowActive, rebooting, finished, navFrozen;
    float slowVolume = 1f, fastVolume = 1f;

    void Awake()
    {
        for (int i = 0; i < breakers.Length; i++)
        {
            int idx = i;
            breakers[i].onClick.AddListener(() => OnBreaker(idx));
        }
        if (heartbeatSlow != null) slowVolume = heartbeatSlow.volume;
        if (heartbeatFast != null) fastVolume = heartbeatFast.volume;
    }

    void OnEnable()
    {
        bool broken = nav.HasFlag("wifiBroken");
        if (okScreen != null) okScreen.SetActive(!broken);
        foreach (var b in breakers) b.gameObject.SetActive(broken);
        ClearGlows();

        if (!broken)
        {
            if (voice != null && workingFineLine != null) voice.PlayOneShot(workingFineLine);
            return;
        }
        ResetAll();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        Stop(heartbeatSlow); Stop(heartbeatFast); Stop(hum);   // music keeps going into the chase
        ReleaseNav();
    }

    void ResetAll()
    {
        StopAllCoroutines();
        ReleaseNav();
        rebooting = false; finished = false; glowActive = false; step = 0;

        order.Clear();
        for (int i = 0; i < breakers.Length; i++) order.Add(i);
        for (int i = order.Count - 1; i > 0; i--)               // shuffle
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        if (heartbeatSlow != null) { heartbeatSlow.pitch = 1f; heartbeatSlow.volume = slowVolume; heartbeatSlow.Play(); }
        StartCoroutine(GlowAfter(firstGlowDelay));
    }

    IEnumerator GlowAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        glowActive = true;
    }

    void Update()
    {
        if (!glowActive || rebooting || finished || step >= order.Count) return;
        var c = glowColor;
        c.a = Mathf.Lerp(0.15f, 1f, Mathf.PingPong(Time.time * pulseSpeed, 1f));
        glows[order[step]].color = c;
    }

    void OnBreaker(int i)
    {
        if (rebooting || finished || !glowActive || step >= order.Count) return;

        if (i != order[step]) { Play(wrongClip); return; }

        Play(clickClip);
        SetGlowAlpha(i, 0f);
        glowActive = false;
        step++;

        if (step >= order.Count) StartCoroutine(Reboot());
        else StartCoroutine(GlowAfter(UnityEngine.Random.Range(gapBetween.x, gapBetween.y)));
    }

    IEnumerator Reboot()
    {
        rebooting = true;
        nav.Freeze();
        navFrozen = true;
        onRebootStart.Invoke();

        if (hum != null) { hum.volume = humStart; hum.Play(); }
        if (music != null) { music.volume = 0f; music.Play(); }
        if (heartbeatFast != null) { heartbeatFast.volume = 0f; heartbeatFast.Play(); }
        foreach (var ts in timeline) StartCoroutine(PlayAt(ts));

        float t = 0f;
        while (t < rebootSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / rebootSeconds);

            if (hum != null) hum.volume = Mathf.Lerp(humStart, humEnd, k);
            if (music != null) music.volume = Mathf.Lerp(0f, musicMax, k);

            if (heartbeatFast != null)
            {
                float x = Mathf.Clamp01(t / 2f);                 // crossfade over 2 seconds
                if (heartbeatSlow != null) heartbeatSlow.volume = Mathf.Lerp(slowVolume, 0f, x);
                heartbeatFast.volume = Mathf.Lerp(0f, fastVolume, x);
            }
            else if (heartbeatSlow != null)
            {
                heartbeatSlow.pitch = Mathf.Lerp(1f, 1.4f, k);   // no fast clip: speed up the slow one
            }
            yield return null;
        }

        Stop(hum);
        Play(doneChime);
        rebooting = false;
        finished = true;

        nav.SetFlag("wifiBroken", false);
        nav.SetFlag("wifiFixed");
        onFixed.Invoke();
        ReleaseNav();                    // the back button returns
    }

    IEnumerator PlayAt(TimedSound ts)
    {
        yield return new WaitForSeconds(ts.time);
        if (sfx != null && ts.clip != null) sfx.PlayOneShot(ts.clip, ts.volume);
    }

    void ReleaseNav()
    {
        if (!navFrozen) return;
        navFrozen = false;
        if (nav != null) nav.Unfreeze();
    }

    void ClearGlows() { for (int i = 0; i < glows.Length; i++) SetGlowAlpha(i, 0f); }

    void SetGlowAlpha(int i, float a)
    {
        var c = glowColor; c.a = a;
        glows[i].color = c;
    }

    void Stop(AudioSource s) { if (s != null) s.Stop(); }
    void Play(AudioClip c) { if (sfx != null && c != null) sfx.PlayOneShot(c); }
}