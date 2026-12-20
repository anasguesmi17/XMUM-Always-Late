using System.Collections;
using TMPro;
using UnityEngine;

// Runs the extra challenge in a level without changing the game logic scripts:
// oncoming e-scooters (with a warning flash first), durians dropping from the campus trees,
// and the hit effects shared by every hazard (flash, pop-up text, monkeys stealing time, venom).
public sealed class RetroLevelDirector : MonoBehaviour
{
    public static RetroLevelDirector Instance { get; private set; }

    [Header("Scene")]
    [SerializeField] private GameManager manager;
    [SerializeField] private TestPlayerMovement player;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Vector2 lanes = new Vector2(-2.95f, 0.25f);
    [SerializeField] private float finishX = 166f;

    [Header("Art")]
    [SerializeField] private Sprite[] riderFrames = new Sprite[0];
    [SerializeField] private Sprite warning;
    [SerializeField] private Sprite durian;
    [SerializeField] private Sprite shadow;

    [Header("Scooters")]
    [SerializeField] private Vector2 scooterInterval = new Vector2(5f, 8.5f);
    [SerializeField] private Vector2 scooterSpeed = new Vector2(9f, 12.5f);
    [SerializeField] private float scooterCost = 16f;

    [Header("Durians")]
    [SerializeField] private Vector2 durianInterval = new Vector2(5f, 8.5f);
    [SerializeField] private float durianCost = 12f;

    [Header("Geese under the bridge")]
    [SerializeField] private Vector2 gooseRange = new Vector2(38f, 62f);
    [SerializeField] private Vector2 honkInterval = new Vector2(4f, 8f);

    private Camera view;
    private PlayerEnergy energy;
    private SpriteRenderer playerSprite;
    private float nextScooter, nextDurian, nextHonk;
    private Coroutine flash, venom;

    public Vector2 Lanes => lanes;
    public TestPlayerMovement Player => player;
    public bool Playing => manager != null && manager.CurrentState == GameManager.GameState.Playing;

    private void Awake()
    {
        Instance = this;
        view = Camera.main;
        if (player != null)
        {
            energy = player.GetComponent<PlayerEnergy>();
            playerSprite = player.GetComponent<SpriteRenderer>();
        }

        nextScooter = 6f;
        nextDurian = 9f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!Playing || player == null || player.transform.position.x > finishX - 6f)
            return;

        nextScooter -= Time.deltaTime;
        if (nextScooter <= 0f)
        {
            nextScooter = Random.Range(scooterInterval.x, scooterInterval.y);
            StartCoroutine(Scooter());
        }

        nextHonk -= Time.deltaTime;
        float x = player.transform.position.x;
        if (nextHonk <= 0f && x > gooseRange.x && x < gooseRange.y)
        {
            nextHonk = Random.Range(honkInterval.x, honkInterval.y);
            RetroAudio.Play(RetroAudio.GooseHonk);
        }

        nextDurian -= Time.deltaTime;
        if (nextDurian <= 0f)
        {
            nextDurian = Random.Range(durianInterval.x, durianInterval.y);
            StartCoroutine(Durian());
        }
    }

    // ---------- Hits ----------

    public bool Hit(float cost, string label, Color color)
    {
        if (player == null || !player.TryTakeHazardHit(cost))
            return false;

        RetroAudio.Play(RetroAudio.Warning);
        Popup(player.transform.position + Vector3.up * 2.3f, label, color);
        if (flash != null)
            StopCoroutine(flash);
        flash = StartCoroutine(Flash());
        return true;
    }

    // A monkey grabs your lecture notes: the clock loses some seconds.
    public void StealTime(float seconds)
    {
        CountdownTimer timer = manager != null ? manager.Timer : null;
        if (timer == null)
            return;
        bool running = timer.IsTimerRunning;
        timer.ResetTimer(Mathf.Max(1f, timer.RemainingTime - seconds));
        if (running)
            timer.StartTimer();
    }

    // Snake venom keeps draining energy for a few seconds.
    public void Poison(float total, float seconds)
    {
        if (energy == null)
            return;
        if (venom != null)
            StopCoroutine(venom);
        venom = StartCoroutine(Venom(total, seconds));
    }

    private IEnumerator Venom(float total, float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (Playing)
            {
                energy.Drain(total / seconds * Time.deltaTime);
                if (playerSprite != null)
                    playerSprite.color = Color.Lerp(Color.white, new Color(0.6f, 1f, 0.5f), Mathf.PingPong(t * 4f, 1f));
                t += Time.deltaTime;
            }

            yield return null;
        }

        if (playerSprite != null)
            playerSprite.color = Color.white;
    }

    private IEnumerator Flash()
    {
        for (int i = 0; i < 6 && playerSprite != null; i++)
        {
            playerSprite.color = i % 2 == 0 ? new Color(1f, 0.35f, 0.35f) : Color.white;
            yield return new WaitForSeconds(0.08f);
        }

        if (playerSprite != null)
            playerSprite.color = Color.white;
    }

    // ---------- Pop-up text ----------

    public TextMeshPro Popup(Vector3 position, string text, Color color, float seconds = 0.9f, float size = 4f,
        Transform follow = null)
    {
        var go = new GameObject("Popup " + text);
        go.transform.position = position;
        var label = go.AddComponent<TextMeshPro>();
        if (font != null)
            label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.outlineWidth = 0.25f;
        label.outlineColor = RetroPalette.Ink;
        label.rectTransform.sizeDelta = new Vector2(8f, 1.5f);
        label.GetComponent<MeshRenderer>().sortingOrder = 300;
        StartCoroutine(FloatAway(label, seconds, follow, follow != null ? position - follow.position : Vector3.zero));
        return label;
    }

    private static IEnumerator FloatAway(TextMeshPro label, float seconds, Transform follow, Vector3 offset)
    {
        float t = 0f;
        Vector3 start = label.transform.position;
        while (t < seconds && label != null)
        {
            t += Time.deltaTime;
            float k = t / seconds;
            Vector3 anchor = follow != null ? follow.position + offset : start;
            label.transform.position = anchor + Vector3.up * (follow != null ? 0f : k * 1.2f);
            Color c = label.color;
            c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            label.color = c;
            yield return null;
        }

        if (label != null)
            Destroy(label.gameObject);
    }

    // "!" above an animal that is about to attack.
    public void Alert(Transform target, float seconds) =>
        Popup(target.position + Vector3.up * 1.6f, "!", RetroPalette.Yellow, seconds, 6f, target);

    // ---------- Oncoming e-scooters ----------

    private IEnumerator Scooter()
    {
        if (riderFrames.Length == 0 || view == null)
            yield break;

        // Usually aim at the player's lane, sometimes a random one.
        float playerLane = player.transform.position.y;
        float lane = Random.value < 0.65f
            ? Mathf.Clamp(playerLane + Random.Range(-0.3f, 0.3f), lanes.x, lanes.y)
            : Random.Range(lanes.x, lanes.y);

        // Warning sign at the right edge of the screen first.
        float halfWidth = view.orthographicSize * view.aspect;
        var sign = new GameObject("Scooter Warning");
        var signSprite = sign.AddComponent<SpriteRenderer>();
        signSprite.sprite = warning;
        signSprite.sortingOrder = 290;
        RetroAudio.Play(RetroAudio.ScooterBell);
        float t = 0f;
        while (t < 1.1f)
        {
            if (sign == null)
                yield break;
            sign.transform.position = new Vector3(view.transform.position.x + halfWidth - 0.9f, lane + 0.6f, 0f);
            signSprite.enabled = Mathf.FloorToInt(t * 8f) % 2 == 0;
            if (Playing)
                t += Time.deltaTime;
            yield return null;
        }

        Destroy(sign);
        var rider = new GameObject("Oncoming E-Scooter");
        rider.transform.position = new Vector3(view.transform.position.x + halfWidth + 2f, lane, 0f);
        rider.AddComponent<RetroRider>().Configure(this, riderFrames, Random.Range(scooterSpeed.x, scooterSpeed.y), scooterCost);
    }

    // ---------- Durians ----------

    private IEnumerator Durian()
    {
        if (durian == null || shadow == null)
            yield break;

        float heading = Mathf.Abs(player.HorizontalMotion) > 0.1f ? Mathf.Sign(player.HorizontalMotion) : 1f;
        Vector2 spot = new Vector2(player.transform.position.x + heading * Random.Range(1.5f, 6f),
            Mathf.Clamp(player.transform.position.y + Random.Range(-0.8f, 0.8f), lanes.x, lanes.y));

        var marker = new GameObject("Durian Shadow");
        marker.transform.position = spot;
        var shade = marker.AddComponent<SpriteRenderer>();
        shade.sprite = shadow;
        shade.sortingOrder = 1;
        float t = 0f;
        while (t < 1f)
        {
            marker.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, t);
            if (Playing)
                t += Time.deltaTime;
            yield return null;
        }

        var fruit = new GameObject("Falling Durian");
        var fruitSprite = fruit.AddComponent<SpriteRenderer>();
        fruitSprite.sprite = durian;
        fruitSprite.sortingOrder = 120;
        t = 0f;
        while (t < 0.22f)
        {
            fruit.transform.position = (Vector3)spot + Vector3.up * Mathf.Lerp(9f, 0f, t / 0.22f);
            t += Time.deltaTime;
            yield return null;
        }

        fruit.transform.position = spot;
        RetroAudio.Play(RetroAudio.Pop);
        Vector2 offset = (Vector2)player.transform.position - spot;
        if (Mathf.Abs(offset.x) < 0.75f && Mathf.Abs(offset.y) < 0.5f)
            Hit(durianCost, "DURIAN!", RetroPalette.Yellow);

        Destroy(marker);
        yield return new WaitForSeconds(1.4f);
        Destroy(fruit);
    }
}
