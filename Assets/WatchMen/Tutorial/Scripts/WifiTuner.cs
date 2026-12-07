using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections.Generic;

public class WifitTuner : MonoBehaviour
{
    public UnityEvent onFixed;     // move any "fixed" sounds here
    public SpotNavigator nav;

    [Header("Parts")]
    public Button powerLever;            // always visible, outside both case objects
    public Button hatchButton;           // always visible, over the lid
    public GameObject closedCase;
    public GameObject openCase;
    public Button[] switchButtons;       // 4, inside openCase
    public Image[] lights;               // 4, L1 to L4, inside openCase
    public TMP_Text statusText;          // optional

    [Header("Look (optional)")]
    public Sprite leverUpSprite, leverDownSprite, switchUpSprite, switchDownSprite;
    public Color red = new Color(1f, 0.25f, 0.25f);
    public Color green = new Color(0.3f, 1f, 0.3f);

    [Header("Reboot")]
    public float rebootSeconds = 10f;
    public AudioSource hum;              // loop on, Play On Awake off
    public float humStartVolume = 0.2f, humEndVolume = 1f;

    [Header("Audio (all optional)")]
    public AudioSource sfx;
    public AudioClip leverClunk, switchClick, hatchOpenClip, hatchCloseClip, errorBuzz, lockedRattle, doneChime;
    public AudioSource voice;           // optional
    public AudioClip workingFineLine;   // optional

    [Header("Events")]
    public UnityEvent onRebootStart;     // spooky sounds go here
    public UnityEvent onRebootEnd;
    public GameObject okScreen;

    bool powerOn, hatchIsOpen, rebooting, rebootDone, navFrozen;
    bool[] isUp;
    int lit;

    void Awake()
    {
        powerLever.onClick.AddListener(OnLever);
        hatchButton.onClick.AddListener(OnHatch);
        for (int i = 0; i < switchButtons.Length; i++)
        {
            int idx = i;
            switchButtons[i].onClick.AddListener(() => OnSwitch(idx));
        }
    }

    void OnEnable()
    {
        bool broken = nav.HasFlag("wifiBroken");
        okScreen.SetActive(!broken);
        powerLever.gameObject.SetActive(broken);
        hatchButton.gameObject.SetActive(broken);

        if (!broken)
        {
            closedCase.SetActive(false);
            openCase.SetActive(false);
            if (voice != null && workingFineLine != null) voice.PlayOneShot(workingFineLine);
            return;
        }
        ResetAll();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (hum != null) hum.Stop();
        ReleaseNav();
    }

    void ResetAll()
    {
        StopAllCoroutines();
        ReleaseNav();

        powerOn = true; hatchIsOpen = false; rebooting = false; rebootDone = false; lit = 0;
        closedCase.SetActive(true);
        openCase.SetActive(false);
        ShowPart(powerLever, true, leverUpSprite, leverDownSprite);

        isUp = new bool[switchButtons.Length];
        for (int i = 0; i < isUp.Length; i++)
        {
            isUp[i] = true;
            ShowPart(switchButtons[i], true, switchUpSprite, switchDownSprite);
            lights[i].color = red;
        }
        SetStatus("");
    }

    void OnLever()
    {
        if (rebooting || rebootDone) return;

        if (powerOn)
        {
            // cut the power: every switch drops, every light goes red
            powerOn = false;
            lit = 0;
            ShowPart(powerLever, false, leverUpSprite, leverDownSprite);
            for (int i = 0; i < isUp.Length; i++)
            {
                isUp[i] = false;
                ShowPart(switchButtons[i], false, switchUpSprite, switchDownSprite);
                lights[i].color = red;
            }
            Play(leverClunk);
            SetStatus("POWER OFF");
            return;
        }

        // trying to turn it back on
        if (lit < switchButtons.Length)
        {
            Play(errorBuzz);
            SetStatus("RESET EVERY SWITCH FIRST");
            return;
        }
        StartCoroutine(Reboot());
    }

    void OnHatch()
    {
        if (rebooting) { Play(lockedRattle); return; }
        if (hatchIsOpen) { CloseHatch(); return; }
        if (powerOn) { Play(lockedRattle); SetStatus("LOCKED"); return; }

        hatchIsOpen = true;
        closedCase.SetActive(false);
        openCase.SetActive(true);
        Play(hatchOpenClip);
    }

    void CloseHatch()
    {
        hatchIsOpen = false;
        closedCase.SetActive(true);
        openCase.SetActive(false);
        Play(hatchCloseClip);

        if (rebootDone)
        {
            SetStatus("");
            ReleaseNav();                // the case is relocked, so they can leave
        }
    }

    void OnSwitch(int i)
    {
        if (!hatchIsOpen || powerOn || rebooting || isUp[i]) return;

        isUp[i] = true;
        ShowPart(switchButtons[i], true, switchUpSprite, switchDownSprite);
        Play(switchClick);

        lights[lit].color = green;       // lights go green in order, whichever switch was clicked
        lit++;
        if (lit >= switchButtons.Length) SetStatus("NOW RESTORE POWER");
    }

    IEnumerator Reboot()
    {
        rebooting = true;
        powerOn = true;
        ShowPart(powerLever, true, leverUpSprite, leverDownSprite);
        Play(leverClunk);

        nav.Freeze();
        navFrozen = true;
        SetStatus("REBOOTING...");
        onRebootStart.Invoke();

        if (hum != null) { hum.volume = humStartVolume; hum.Play(); }

        float t = 0f;
        while (t < rebootSeconds)
        {
            t += Time.deltaTime;
            if (hum != null) hum.volume = Mathf.Lerp(humStartVolume, humEndVolume, t / rebootSeconds);
            yield return null;
        }

        if (hum != null) hum.Stop();
        rebooting = false;
        rebootDone = true;
        Play(doneChime);
        onRebootEnd.Invoke();
        nav.SetFlag("wifiBroken", false);
        nav.SetFlag("wifiFixed");
        onFixed.Invoke();

        if (hatchIsOpen) SetStatus("CONNECTED - CLOSE THE CASE");
        else { SetStatus(""); ReleaseNav(); }   // they already closed it
    }

    void ReleaseNav()
    {
        if (!navFrozen) return;
        navFrozen = false;
        if (nav != null) nav.Unfreeze();
    }

    // swaps sprites if you gave it two, otherwise just flips the part upside down
    void ShowPart(Button b, bool up, Sprite upSprite, Sprite downSprite)
    {
        var img = b.GetComponent<Image>();
        if (upSprite != null && downSprite != null && img != null)
        {
            img.sprite = up ? upSprite : downSprite;
            b.transform.localScale = Vector3.one;
        }
        else
        {
            b.transform.localScale = new Vector3(1f, up ? 1f : -1f, 1f);
        }
    }

    void SetStatus(string text) { if (statusText != null) statusText.text = text; }
    void Play(AudioClip c) { if (sfx != null && c != null) sfx.PlayOneShot(c); }
}