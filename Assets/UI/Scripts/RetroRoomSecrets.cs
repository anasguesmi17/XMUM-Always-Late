using System.Collections.Generic;
using TMPro;
using UnityEngine;

// The bedroom's easter eggs: shows what a clicked thing says on the bottom row of the story box
// (so it never covers the room) and counts the ones found, remembered between sessions.
public sealed class RetroRoomSecrets : RetroSecretHost
{
    private const string SaveKey = "xmum.roomSecrets";
    private const float TalkSeconds = 3f;

    [SerializeField] private GameObject box;                // secrets only answer while the story box is open
    [SerializeField] private TMP_Text hint, prompt, line;
    [SerializeField] private int total;

    private readonly HashSet<string> found = new HashSet<string>();
    private float talkUntil;

    public void Configure(GameObject storyBox, TMP_Text hintText, TMP_Text promptText, TMP_Text secretText, int secretCount)
    {
        box = storyBox;
        hint = hintText;
        prompt = promptText;
        line = secretText;
        total = secretCount;
    }

    private void Awake()
    {
        foreach (string id in PlayerPrefs.GetString(SaveKey, "").Split(','))
            if (id.Length > 0)
                found.Add(id);
        ShowCount();
        Talk(false);
    }

    public override void Found(RetroSecret secret)
    {
        if (!box.activeInHierarchy)
            return;
        RetroAudio.Play(secret.Sound);
        line.text = secret.NextLine(false);
        talkUntil = Time.unscaledTime + TalkSeconds;
        Talk(true);
        if (!found.Add(secret.Id))
            return;
        PlayerPrefs.SetString(SaveKey, string.Join(",", found));
        PlayerPrefs.Save();
        ShowCount();
        if (found.Count >= total)
            RetroAudio.Play(RetroAudio.Victory);
    }

    private void ShowCount() =>
        hint.text = found.Count >= total ? "ENTER: NEXT    ALL ROOM SECRETS FOUND!"
            : $"ENTER: NEXT    ROOM SECRETS {found.Count}/{total}";

    // The secret's line takes the place of the hint and the prompt for a moment.
    private void Talk(bool talking)
    {
        line.enabled = talking;
        hint.enabled = !talking;
        prompt.alpha = talking ? 0f : 1f;
    }

    private void Update()
    {
        if (line.enabled && Time.unscaledTime > talkUntil)
            Talk(false);
    }
}
