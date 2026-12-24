using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Counts the easter eggs found on the main menu (remembered between sessions), shows what they say in the bottom bar,
// and listens for the classic cheat code: up up down down left right left right B A = monkey stampede!
public sealed class RetroMenuSecrets : RetroSecretHost
{
    private const string SaveKey = "xmum.menuSecrets";
    private const string StampedeId = "stampede";

    private static readonly KeyCode[] Code =
    {
        KeyCode.UpArrow, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.DownArrow, KeyCode.LeftArrow,
        KeyCode.RightArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.B, KeyCode.A,
    };

    private static readonly KeyCode[] ArrowKeys =
    {
        KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
    };

    [SerializeField] private RetroMenuScene scene;
    [SerializeField] private RectTransform marker;          // small "!" above the thing that was clicked
    [SerializeField] private TMP_Text hint, counter;
    [SerializeField] private RectTransform stampede;        // a row of monkeys parked off-screen
    [SerializeField] private int total = 7;

    private readonly HashSet<string> found = new HashSet<string>();
    private readonly List<KeyCode> recentKeys = new List<KeyCode>();
    private string controls;
    private float talkUntil;
    private bool talking;
    private bool running;

    public void Configure(RetroMenuScene menuScene, RectTransform mark, TMP_Text hintText, TMP_Text counterText,
        RectTransform monkeys, int secretCount)
    {
        scene = menuScene;
        marker = mark;
        hint = hintText;
        counter = counterText;
        stampede = monkeys;
        total = secretCount;
    }

    private void Awake()
    {
        foreach (string id in PlayerPrefs.GetString(SaveKey, "").Split(','))
            if (id.Length > 0)
                found.Add(id);
        controls = hint.text;
        marker.gameObject.SetActive(false);
        stampede.gameObject.SetActive(false);
        ShowCount();
    }

    public override void Found(RetroSecret secret)
    {
        if (secret.ChangesTime)
            scene.NextTime();
        RetroAudio.Play(secret.Sound);
        Say(secret.NextLine(scene.TimeOfDay == 2), (RectTransform)secret.transform);
        Remember(secret.Id);
    }

    private void Remember(string id)
    {
        if (!found.Add(id))
            return;
        PlayerPrefs.SetString(SaveKey, string.Join(",", found));
        PlayerPrefs.Save();
        ShowCount();
        if (found.Count >= total)
            RetroAudio.Play(RetroAudio.Victory);
    }

    private void ShowCount() =>
        counter.text = found.Count >= total ? "ALL SECRETS FOUND!" : $"SECRETS {Mathf.Min(found.Count, total)}/{total}";

    private void Say(string line, RectTransform speaker)
    {
        if (string.IsNullOrEmpty(line))
            return;
        hint.text = line;
        hint.color = RetroPalette.Yellow;
        talking = true;
        talkUntil = Time.unscaledTime + 2.6f;

        // A small mark above what was clicked, or below it when there is no room.
        marker.gameObject.SetActive(false);                 // re-enabling replays the pop-in animation
        marker.gameObject.SetActive(true);
        var corners = new Vector3[4];
        speaker.GetWorldCorners(corners);
        var area = (RectTransform)marker.parent;
        Vector2 top = area.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
        Vector2 bottom = area.InverseTransformPoint((corners[0] + corners[3]) * 0.5f);
        float half = marker.sizeDelta.y * 0.5f;
        Rect room = area.rect;
        float y = top.y + half + 8f;
        if (y + half > room.yMax - 10f)
            y = bottom.y - half - 12f;
        marker.anchoredPosition = new Vector2(Mathf.Clamp(top.x, room.xMin + 44f, room.xMax - 44f), y);
    }

    private void StopTalking()
    {
        talking = false;
        hint.text = controls;
        hint.color = RetroPalette.Cream;
        marker.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (talking && Time.unscaledTime > talkUntil)
            StopTalking();

        if (Input.anyKeyDown && CodeEntered())
            StartStampede();

        if (!running)
            return;
        stampede.anchoredPosition += Vector2.right * (700f * Time.unscaledDeltaTime);
        float edge = ((RectTransform)stampede.parent).rect.width * 0.5f + stampede.sizeDelta.x * 0.5f;
        if (stampede.anchoredPosition.x > edge)
        {
            running = false;
            stampede.gameObject.SetActive(false);
        }
    }

    // Remembers the latest key presses, so a wrong or extra key never blocks the next try.
    // Letters are read as typed text, because KeyCode.A is the Q key on a French (AZERTY) keyboard.
    private bool CodeEntered()
    {
        foreach (KeyCode key in ArrowKeys)
            if (Input.GetKeyDown(key))
                recentKeys.Add(key);
        foreach (char letter in Input.inputString)
            if (letter == 'b' || letter == 'B')
                recentKeys.Add(KeyCode.B);
            else if (letter == 'a' || letter == 'A')
                recentKeys.Add(KeyCode.A);
        while (recentKeys.Count > Code.Length)
            recentKeys.RemoveAt(0);
        if (recentKeys.Count < Code.Length)
            return false;
        for (int i = 0; i < Code.Length; i++)
            if (recentKeys[i] != Code[i])
                return false;
        recentKeys.Clear();
        return true;
    }

    public void StartStampede()
    {
        if (running)
            return;
        running = true;
        float edge = ((RectTransform)stampede.parent).rect.width * 0.5f + stampede.sizeDelta.x * 0.5f;
        stampede.anchoredPosition = new Vector2(-edge, stampede.anchoredPosition.y);
        stampede.gameObject.SetActive(true);
        RetroAudio.Play(RetroAudio.Warning);
        Remember(StampedeId);
    }
}
