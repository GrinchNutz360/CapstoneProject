using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class SkillCheckQte : MonoBehaviour
{
    [Header("Play area")]
    public RectTransform area;          // full-screen container, pivot (0.5, 0.5), starts disabled
    public Button target;               // anchors + pivot centered
    public Image timerFill;             // optional: radial-filled child of the button

    [Header("Rules")]
    public int maxMisses = 3;           // the 3rd miss kills
    public float duration = 12f;
    public VideoClip matchClip;         // optional: use this clip's length instead of Duration
    public Vector2 gap = new Vector2(0.4f, 1.1f);
    public float lifetimeStart = 1.4f, lifetimeEnd = 0.9f;
    public float edgeMargin = 80f;
    public float minMove = 350f;        // new button must be this far from the last one

    [Header("Strikes (optional)")]
    public Image[] strikeIcons;
    public Color strikeOff = new Color(1f, 1f, 1f, 0.3f);
    public Color strikeOn = new Color(1f, 0.2f, 0.2f, 1f);

    [Header("Vignette and shake")]
    public RawImage vignette;           // Raycast Target off, texture can stay empty
    public Color vignetteTint = new Color(0.55f, 0f, 0f, 1f);
    public RectTransform[] shakeTargets; // the video RawImages (A, B and Still)
    public float shakeBase = 2f, shakePerStrike = 4f, shakeKick = 10f;

    [Header("Audio (optional)")]
    public AudioSource sfx;
    public AudioClip appearClip, hitClip, missClip;

    bool running, clicked;
    int misses;
    float elapsed, totalTime, kick;
    Vector2 lastPos;
    Vector2[] baseAnchored;
    Vector3[] baseScale;
    Coroutine spawner;

    void Awake() => target.onClick.AddListener(() => clicked = true);

    void Start()
    {
        target.gameObject.SetActive(false);
        area.gameObject.SetActive(false);
        if (vignette != null) vignette.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        running = false;
        RestoreShake();
    }

    public IEnumerator Run(System.Action<bool> result)
    {
        totalTime = matchClip != null ? (float)matchClip.length : duration;
        elapsed = 0f; misses = 0; kick = 0f; clicked = false; lastPos = Vector2.zero;

        area.gameObject.SetActive(true);
        target.gameObject.SetActive(false);
        UpdateIcons();
        StoreShake();
        PrepareVignette();

        running = true;
        spawner = StartCoroutine(Spawner());

        while (running && elapsed < totalTime && misses < maxMisses)
            yield return null;

        running = false;
        if (spawner != null) StopCoroutine(spawner);
        target.gameObject.SetActive(false);
        area.gameObject.SetActive(false);
        RestoreShake();
        StartCoroutine(FadeVignette());

        result(misses < maxMisses);
    }

    IEnumerator Spawner()
    {
        yield return new WaitForSeconds(0.8f);

        while (running)
        {
            float k = Mathf.Clamp01(elapsed / totalTime);
            float life = Mathf.Lerp(lifetimeStart, lifetimeEnd, k);

            Place();
            clicked = false;
            target.gameObject.SetActive(true);
            Play(appearClip);

            float left = life;
            while (left > 0f && !clicked && running)
            {
                left -= Time.deltaTime;
                if (timerFill != null) timerFill.fillAmount = Mathf.Clamp01(left / life);
                yield return null;
            }
            target.gameObject.SetActive(false);
            if (!running) yield break;

            if (clicked) Play(hitClip);
            else
            {
                misses++;
                kick = 1f;
                Play(missClip);
                UpdateIcons();
            }

            yield return new WaitForSeconds(Random.Range(gap.x, gap.y));
        }
    }

    void Place()
    {
        var rt = (RectTransform)target.transform;
        float hw = area.rect.width * 0.5f - edgeMargin - rt.rect.width * 0.5f;
        float hh = area.rect.height * 0.5f - edgeMargin - rt.rect.height * 0.5f;

        Vector2 p = lastPos;
        for (int i = 0; i < 8; i++)
        {
            p = new Vector2(Random.Range(-hw, hw), Random.Range(-hh, hh));
            if (Vector2.Distance(p, lastPos) >= minMove) break;
        }
        lastPos = p;
        rt.anchoredPosition = p;
    }

    void Update()
    {
        if (!running) return;
        elapsed += Time.deltaTime;
        float k = Mathf.Clamp01(elapsed / totalTime);

        if (vignette != null)
        {
            float pulse = Mathf.Sin(Time.time * (4f + misses * 3f)) * 0.5f + 0.5f;
            var c = vignetteTint;
            c.a = Mathf.Clamp01(0.2f + 0.2f * k + 0.25f * misses + 0.15f * pulse);
            vignette.color = c;
        }

        kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 2.5f);
        float mag = shakeBase * (0.5f + k) + shakePerStrike * misses + shakeKick * kick;
        for (int i = 0; i < shakeTargets.Length; i++)
        {
            shakeTargets[i].anchoredPosition = baseAnchored[i] + Random.insideUnitCircle * mag;
            shakeTargets[i].localScale = baseScale[i] * (1f + mag / 700f);   // slight zoom hides the screen edges
        }
    }

    void UpdateIcons()
    {
        for (int i = 0; i < strikeIcons.Length; i++)
            strikeIcons[i].color = i < misses ? strikeOn : strikeOff;
    }

    void StoreShake()
    {
        baseAnchored = new Vector2[shakeTargets.Length];
        baseScale = new Vector3[shakeTargets.Length];
        for (int i = 0; i < shakeTargets.Length; i++)
        {
            baseAnchored[i] = shakeTargets[i].anchoredPosition;
            baseScale[i] = shakeTargets[i].localScale;
        }
    }

    void RestoreShake()
    {
        if (baseAnchored == null) return;
        for (int i = 0; i < shakeTargets.Length; i++)
        {
            shakeTargets[i].anchoredPosition = baseAnchored[i];
            shakeTargets[i].localScale = baseScale[i];
        }
        baseAnchored = null;
    }

    void PrepareVignette()
    {
        if (vignette == null) return;
        if (vignette.texture == null) vignette.texture = MakeVignette(256);
        vignette.raycastTarget = false;
        var c = vignetteTint; c.a = 0f;
        vignette.color = c;
        vignette.gameObject.SetActive(true);
    }

    IEnumerator FadeVignette()
    {
        if (vignette == null) yield break;
        var c = vignette.color;
        float a0 = c.a, t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(a0, 0f, t / 0.6f);
            vignette.color = c;
            yield return null;
        }
        vignette.gameObject.SetActive(false);
    }

    // white circle gradient, transparent in the middle and solid at the edges; tinted by RawImage.color
    static Texture2D MakeVignette(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x / (size - 1f) * 2f - 1f;
                float dy = y / (size - 1f) * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0.35f, 1.2f, d)));
            }
        tex.Apply();
        return tex;
    }

    void Play(AudioClip c) { if (sfx != null && c != null) sfx.PlayOneShot(c); }
}