using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The wake-up introduction: the student sleeps, the alarm rings at 7:57, they jump out of bed,
// the story text types out, then the screen fades to black and Level 1 starts.
// Enter / Space / click skips the typing or moves on; Esc skips the whole intro.
public sealed class RetroIntro : MonoBehaviour
{
    [SerializeField] private GameSceneNavigation navigation;
    [SerializeField] private RetroScreenFader fader;
    [SerializeField] private RectTransform shakeRoot;
    [SerializeField] private CanvasGroup darkness;
    [SerializeField] private GameObject asleep;
    [SerializeField] private GameObject awake;
    [SerializeField] private GameObject snore;
    [SerializeField] private GameObject ring;
    [SerializeField] private GameObject surprise;
    [SerializeField] private RectTransform clock;
    [SerializeField] private TMP_Text clockTime;
    [SerializeField] private GameObject captionBox;
    [SerializeField] private TMP_Text caption;
    [SerializeField] private GameObject prompt;
    [SerializeField] private GameObject catAsleep;
    [SerializeField] private GameObject catAwake;
    [SerializeField] private GameObject sunbeam;
    [SerializeField] private Image runner;
    [SerializeField] private Sprite[] runFrames = new Sprite[0];

    [SerializeField, TextArea]
    private string[] lines =
    {
        "IT'S ALREADY 7:57 AM!",
        "YOUR CLASS STARTS AT 8:00 AM!",
        "RUN ACROSS CAMPUS AND REACH YOUR CLASSROOM BEFORE THE TIMER HITS ZERO!",
    };

    [SerializeField, Min(0.005f)] private float letterSeconds = 0.035f;

    private bool leaving;

    private void Start()
    {
        asleep.SetActive(true);
        awake.SetActive(false);
        snore.SetActive(true);
        ring.SetActive(false);
        surprise.SetActive(false);
        captionBox.SetActive(false);
        prompt.SetActive(false);
        catAsleep.SetActive(true);
        catAwake.SetActive(false);
        sunbeam.SetActive(false);
        runner.gameObject.SetActive(false);
        darkness.alpha = 0.8f;
        clockTime.text = "07:56";
        StartCoroutine(Play());
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            Leave();
    }

    private IEnumerator Play()
    {
        fader.FadeIn();
        yield return Wait(1.6f);                       // peaceful sleep...

        // 7:57 - the alarm goes off.
        clockTime.text = "07:57";
        snore.SetActive(false);
        ring.SetActive(true);
        catAsleep.SetActive(false);                    // the cat jumps up too
        catAwake.SetActive(true);
        RetroAudio.Play(RetroAudio.Alarm);
        float ringing = 0f;
        while (ringing < 1.8f)
        {
            float step = Mathf.FloorToInt(ringing * 30f) % 2 == 0 ? 1f : -1f;
            clock.localRotation = Quaternion.Euler(0f, 0f, step * 12f);
            shakeRoot.anchoredPosition = new Vector2(step * 6f, (Mathf.FloorToInt(ringing * 22f) % 2) * 4f);
            ringing += Time.unscaledDeltaTime;
            yield return null;
        }

        clock.localRotation = Quaternion.identity;
        shakeRoot.anchoredPosition = Vector2.zero;

        // The student jumps up and the room lights up.
        ring.SetActive(false);
        asleep.SetActive(false);
        awake.SetActive(true);
        surprise.SetActive(true);
        RetroAudio.Play(RetroAudio.Warning);
        for (int i = 0; i < 4; i++)
        {
            darkness.alpha = 0.8f - 0.2f * (i + 1);
            yield return new WaitForSecondsRealtime(0.06f);
        }

        darkness.alpha = 0f;
        sunbeam.SetActive(true);
        yield return Wait(0.5f);

        // The story text.
        captionBox.SetActive(true);
        foreach (string line in lines)
        {
            yield return TypeLine(line);
            yield return WaitForKey(3.5f);
        }

        surprise.SetActive(false);
        caption.text = "GO! GO! GO!";
        prompt.SetActive(true);
        yield return WaitForKey(-1f);

        // Grab the bag and sprint out of the room.
        captionBox.SetActive(false);
        yield return RunOut();
        Leave();
    }

    private IEnumerator RunOut()
    {
        awake.SetActive(false);
        runner.gameObject.SetActive(true);
        RetroAudio.Play(RetroAudio.Whoosh);
        RectTransform rect = runner.rectTransform;
        float limit = ((RectTransform)rect.parent).rect.width + 40f;
        float running = 0f;
        while (rect.anchoredPosition.x < limit)
        {
            running += Time.unscaledDeltaTime;
            if (runFrames.Length > 0)
                runner.sprite = runFrames[Mathf.FloorToInt(running / 0.08f) % runFrames.Length];
            rect.anchoredPosition += new Vector2(1500f * Time.unscaledDeltaTime, 0f);
            yield return null;
        }
    }

    private IEnumerator TypeLine(string line)
    {
        caption.text = line;
        caption.maxVisibleCharacters = 0;
        for (int i = 1; i <= line.Length; i++)
        {
            caption.maxVisibleCharacters = i;
            if (line[i - 1] != ' ' && i % 2 == 0)
                RetroAudio.Play(RetroAudio.Type);

            // Pressing a key shows the rest of the line at once.
            if (Pressed())
                break;
            yield return new WaitForSecondsRealtime(letterSeconds);
        }

        caption.maxVisibleCharacters = line.Length;
        yield return null; // so the same key press does not also skip the next wait
    }

    // Waits for Enter / Space / click, or for the time to run out (seconds < 0 waits forever).
    private IEnumerator WaitForKey(float seconds)
    {
        float waited = 0f;
        while (!Pressed() && (seconds < 0f || waited < seconds))
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return null;
    }

    private static IEnumerator Wait(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
    }

    private static bool Pressed() =>
        Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
        Input.GetKeyDown(KeyCode.Space) || (Input.GetMouseButtonDown(0) && !OverSecret());

    // Clicking a hidden thing in the room must not also skip the story text.
    private static bool OverSecret()
    {
        if (EventSystem.current == null)
            return false;
        var pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        return hits.Count > 0 && hits[0].gameObject.GetComponent<RetroSecret>() != null;
    }

    private void Leave()
    {
        if (leaving)
            return;
        leaving = true;
        StopAllCoroutines();
        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        RetroAudio.Play(RetroAudio.Whoosh);
        yield return fader.FadeOut();
        navigation.ContinueToLevelOne();
    }
}
