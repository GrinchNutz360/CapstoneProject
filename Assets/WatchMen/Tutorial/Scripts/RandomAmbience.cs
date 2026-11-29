using System.Collections;
using UnityEngine;

public class RandomAmbience : MonoBehaviour
{
    public SpotNavigator nav;
    public AudioSource source;       // Output: Ambience group, Loop off, Play On Awake off, Spatial Blend 0
    public AudioClip[] clips;

    [Header("Timing")]
    public float firstDelay = 20f;                     // quiet start to the level
    public Vector2 gap = new Vector2(25f, 70f);        // random seconds between sounds

    [Header("Variation")]
    public Vector2 volume = new Vector2(0.15f, 0.4f);
    public Vector2 pitch = new Vector2(0.9f, 1.05f);
    public float panRange = 0.8f;                      // sounds come from the left or right

    [Header("Blocking")]
    public string blockFlag = "noAmbience";
    public bool blockWhileFrozen = true;               // events freeze the Navigator, so they block too
    public float fadeOutTime = 1.5f;

    bool manualMute;
    int lastIndex = -1;

    bool Blocked =>
        manualMute ||
        (nav != null && ((blockWhileFrozen && nav.IsFrozen) || nav.HasFlag(blockFlag)));

    // usable from spot On Enter / On Leave events
    public void Mute() => manualMute = true;
    public void Unmute() => manualMute = false;

    IEnumerator Start()
    {
        yield return Wait(firstDelay);
        while (true)
        {
            yield return Wait(Random.Range(gap.x, gap.y));
            if (clips.Length == 0) continue;

            PlayRandom();
            while (source.isPlaying)
            {
                if (Blocked) { yield return FadeOut(); break; }
                yield return null;
            }
        }
    }

    // the countdown only ticks while nothing important is happening
    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (!Blocked) t += Time.deltaTime;
            yield return null;
        }
    }

    void PlayRandom()
    {
        int i;
        do { i = Random.Range(0, clips.Length); } while (clips.Length > 1 && i == lastIndex);
        lastIndex = i;

        source.clip = clips[i];
        source.volume = Random.Range(volume.x, volume.y);
        source.pitch = Random.Range(pitch.x, pitch.y);
        source.panStereo = Random.Range(-panRange, panRange);
        source.Play();
    }

    IEnumerator FadeOut()
    {
        float start = source.volume, t = 0f;
        while (t < fadeOutTime) { t += Time.deltaTime; source.volume = Mathf.Lerp(start, 0f, t / fadeOutTime); yield return null; }
        source.Stop();
    }
}