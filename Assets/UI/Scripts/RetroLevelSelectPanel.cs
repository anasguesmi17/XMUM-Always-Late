using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The LEVELS screen: five cards showing which levels are unlocked and the best grade in each.
// What is unlocked and the best times come from GameProgress, which the levels save when they are won.
public sealed class RetroLevelSelectPanel : MonoBehaviour
{
    private static readonly string[] Names =
    {
        "MORNING LECTURE", "RAINY RUSH", "FINAL EXAM", "11:59 DEADLINE", "GRADUATION DAY"
    };

    private static readonly Color[] Skies =
    {
        RetroPalette.Hex(0x6EC3EE), RetroPalette.Hex(0x4A5A78), RetroPalette.Hex(0xE08A5B), RetroPalette.Hex(0x1F2A52),
        RetroPalette.Hex(0xF2C572)
    };

    private static readonly Color LockedCard = RetroPalette.Hex(0x9A98A6);

    private sealed class Card
    {
        public RetroButton Button;
        public Image Picture, Padlock;
        public TMP_Text Status;
        public Coroutine Shake;
    }

    private readonly Card[] cards = new Card[5];
    private bool loading;

    public Selectable First => cards[0].Button.GetComponent<Selectable>();

    /// <summary>Builds the hidden screen inside the main menu.</summary>
    public static RetroLevelSelectPanel Create(Transform menu, RetroRuntimeKit kit, UnityEngine.Events.UnityAction back)
    {
        Image panel = kit.Screen(menu, "Level Select Panel", "CHOOSE A LEVEL", RetroPalette.Orange,
            new Vector2(0f, -110f), new Vector2(1560f, 640f));
        var select = panel.gameObject.AddComponent<RetroLevelSelectPanel>();
        for (int i = 0; i < select.cards.Length; i++)
            select.cards[i] = select.BuildCard(kit, i + 1, new Vector2((i - 2) * 294f, 12f));
        kit.Button(panel.transform, "BACK", new Vector2(0f, -250f), new Vector2(320f, 72f), 28f, back);
        return select;
    }

    private Card BuildCard(RetroRuntimeKit kit, int level, Vector2 position)
    {
        var size = new Vector2(270f, 380f);
        var card = new Card
        {
            Button = kit.Button(transform, "LEVEL " + level, position, size, 22f, () => Choose(level))
        };
        Transform face = card.Button.transform.Find("Face");
        face.Find("Label").GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 158f);
        face.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 40f);
        face.Find("Cursor").GetComponent<RectTransform>().anchoredPosition = new Vector2(-112f, 158f);

        card.Picture = kit.Panel(face, "Picture", new Vector2(0f, 48f), new Vector2(222f, 164f), Skies[level - 1], 0f, 0.5f);
        RetroRuntimeKit.Picture(card.Picture.transform, "Icon", RetroPixelIcons.Level(level), Vector2.zero, 9f);
        card.Padlock = RetroRuntimeKit.Picture(card.Picture.transform, "Padlock", RetroPixelIcons.Lock(), Vector2.zero, 8f);
        kit.Title(face, "Name", $"{level}. {Names[level - 1]}", 18f, RetroPalette.Ink, new Vector2(0f, -76f), new Vector2(236f, 64f));
        card.Status = kit.Title(face, "Status", "", 20f, RetroPalette.Ink, new Vector2(0f, -144f), new Vector2(240f, 40f));
        return card;
    }

    private void OnEnable()
    {
        loading = false;
        for (int i = 0; i < cards.Length; i++)
            if (cards[i] != null)
                Refresh(cards[i], i + 1);
    }

    private static void Refresh(Card card, int level)
    {
        bool open = GameProgress.IsUnlocked(level);
        card.Button.SetNormalColor(open ? RetroPalette.Cream : LockedCard);
        card.Button.Silent = !open;
        card.Picture.color = open ? Skies[level - 1] : RetroPalette.Hex(0x5C5B70);
        card.Picture.transform.Find("Icon").gameObject.SetActive(open);
        card.Padlock.gameObject.SetActive(!open);
        card.Status.text = open ? "BEST: " + Grade(GameProgress.BestTimeLeft(level)) : "LOCKED";
        card.Status.color = open ? RetroPalette.Ink : RetroPalette.Hex(0xA11D2B);
        card.Status.rectTransform.anchoredPosition = new Vector2(0f, -144f);
        card.Shake = null;
    }

    private static string Grade(float timeLeft) =>
        timeLeft <= 0f ? "--" : timeLeft >= 0.5f ? "A+" : timeLeft >= 0.35f ? "A" : timeLeft >= 0.2f ? "B" :
        timeLeft >= 0.1f ? "C" : "D";

    private void Choose(int level)
    {
        if (loading)
            return;

        Card card = cards[level - 1];
        if (!GameProgress.IsUnlocked(level))
        {
            RetroAudio.Play(RetroAudio.Back);
            if (card.Shake != null)
                StopCoroutine(card.Shake);
            card.Shake = StartCoroutine(Shake(card.Status.rectTransform));
            return;
        }

        string path = $"Assets/Scenes/Level{level}.unity";
        if (!Application.CanStreamedLevelBeLoaded(path))
        {
            Debug.LogError("Scene is missing from Build Settings: " + path, this);
            return;
        }

        loading = true;
        StartCoroutine(Load(path));
    }

    private static IEnumerator Shake(RectTransform label)
    {
        for (int i = 0; i < 8; i++)
        {
            label.anchoredPosition = new Vector2(i % 2 == 0 ? 8f : -8f, -144f);
            yield return new WaitForSecondsRealtime(0.04f);
        }

        label.anchoredPosition = new Vector2(0f, -144f);
    }

    private IEnumerator Load(string path)
    {
        RetroAudio.Play(RetroAudio.Whoosh);
        RectTransform curtain = RetroRuntimeKit.Stretch(
            RetroRuntimeKit.Node(GetComponentInParent<Canvas>().rootCanvas.transform, "Screen Fade", Vector2.zero, Vector2.zero));
        curtain.gameObject.AddComponent<Image>();
        yield return curtain.gameObject.AddComponent<RetroScreenFader>().FadeOut();
        Time.timeScale = 1f;
        SceneManager.LoadScene(path, LoadSceneMode.Single);
    }
}
