using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The set pieces of the two finales. Level 3 (the final exam):
//  1. Exam notes to grab on the way: +2 seconds each, and an energy boost for finding all of them.
//  2. Giant durians that roll down the hill, one or two lanes at a time (one lane is always free).
//  3. The Monkey King, who chases the student over the last stretch and throws durians ahead of them.
// Level 5 (graduation) is the rematch on a flat road: golden notes and a faster Monkey King, no rolling durians.
// Everything is announced first (arrow or red ring) and follows the road, so it works on foot and by scooter.
public sealed class RetroFinalRush : MonoBehaviour
{
    public const string RollerName = "Rolling Durian", ShotName = "King Shot Ring", KingName = "Monkey King";

    private const string GraduationPrefab = "Level 5 Finale";

    [Header("Which finale")]
    [SerializeField] private bool flatLinearFinale;             // Level 5: one flat road, no hill
    [SerializeField] private bool enableRollingDurians = true;
    [Tooltip("Used only when the level has no obstacle director of its own yet.")]
    [SerializeField] private ObstacleDirector directorPrefab;
    [SerializeField] private ObstacleLevelProfile directorProfile;

    [Header("Art")]
    [SerializeField] private Sprite note;
    [SerializeField] private Sprite giantDurian;
    [SerializeField] private Sprite smallDurian;
    [SerializeField] private Sprite[] kingRun = new Sprite[0];
    [SerializeField] private Sprite kingThrow;

    [Header("Exam notes (x, height above the road centre line)")]
    [SerializeField] private Vector2[] noteSpots =
    {
        new Vector2(26f, -2.4f), new Vector2(57f, -0.2f), new Vector2(87f, -2.4f),
        new Vector2(136f, -0.2f), new Vector2(149f, -2.4f)
    };
    [SerializeField, Min(0f)] private float secondsPerNote = 2f;
    [SerializeField, Min(0f)] private float allNotesEnergy = 25f;

    [Header("Rolling durians (hill)")]
    [SerializeField] private Vector2 hillStretch = new Vector2(114f, 145f);
    [SerializeField, Min(1f)] private float rollInterval = 3f;
    [SerializeField, Min(0.2f)] private float rollWarning = 0.9f;
    [SerializeField, Min(1f)] private float rollSpeed = 6.5f;
    [SerializeField, Min(0f)] private float rollCost = 10f;

    [Header("Monkey King (last stretch)")]
    [SerializeField] private Vector2 kingStretch = new Vector2(175f, 200f);
    [SerializeField, Min(0.5f)] private float throwInterval = 1.25f;
    [SerializeField, Min(0.3f)] private float throwFlight = 0.95f;
    [SerializeField, Min(0f)] private float throwCost = 9f;
    [SerializeField, Min(0f)] private float catchCost = 12f;

    private static readonly float[] Lanes = { -2.4f, -1.3f, -0.2f };
    private static readonly Color Gold = RetroPalette.Yellow, Danger = RetroPalette.Red;

    private readonly List<SpriteRenderer> notes = new List<SpriteRenderer>();
    private ObstacleDirector director;
    private PrototypeRoad road;
    private TestPlayerMovement movement;
    private int found, rolls;
    private float rollTimer;
    private bool kingStarted;

    private Vector2 Feet => director.Player.transform.position;
    private PrototypeRoad.Segment On => movement != null ? movement.Segment : PrototypeRoad.Segment.Approach;

    private PrototypeRoad.Segment RunRoad => flatLinearFinale ? PrototypeRoad.Segment.Approach : PrototypeRoad.Segment.Exam;

    // Level 5 gets its finale from Resources when it starts, so the scene file does not have to be edited.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void WatchForGraduation()
    {
        SceneManager.sceneLoaded -= AddGraduationFinale;
        SceneManager.sceneLoaded += AddGraduationFinale;
    }

    private static void AddGraduationFinale(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Level5" || FindObjectOfType<RetroFinalRush>() != null)
            return;

        var prefab = Resources.Load<RetroFinalRush>(GraduationPrefab);
        if (prefab != null)
            SceneManager.MoveGameObjectToScene(Instantiate(prefab).gameObject, scene);
    }

    /// <summary>Turns this into the Level 5 version: flat road, four golden notes, a faster king.</summary>
    public void ConfigureGraduation(ObstacleDirector director, ObstacleLevelProfile profile)
    {
        flatLinearFinale = true;
        enableRollingDurians = false;
        directorPrefab = director;
        directorProfile = profile;
        noteSpots = new[] { new Vector2(28f, -2.3f), new Vector2(67f, -0.3f), new Vector2(97f, -2.3f), new Vector2(125f, -0.3f) };
        kingStretch = new Vector2(136f, 163.5f);
        throwInterval = 1.05f;
    }

    public void Configure(Sprite noteArt, Sprite bigDurian, Sprite thrownDurian, Sprite[] run, Sprite throwing)
    {
        note = noteArt;
        giantDurian = bigDurian;
        smallDurian = thrownDurian;
        kingRun = run;
        kingThrow = throwing;
    }

    private void Start()
    {
        director = ObstacleDirector.Instance;
        if (director == null && directorPrefab != null)
        {
            director = Instantiate(directorPrefab);
            director.SetProfile(directorProfile);
        }

        road = director != null ? director.Road : null;
        if (road == null || director.Player == null)
        {
            enabled = false;
            return;
        }

        movement = director.Player.GetComponent<TestPlayerMovement>();
        foreach (Vector2 spot in noteSpots)
        {
            SpriteRenderer page = Piece("Exam Note", note, new Vector2(spot.x, Ground(spot.x) + spot.y), Order(spot.y));
            if (flatLinearFinale)
                page.color = Gold;
            notes.Add(page);
        }
    }

    private void OnDisable()
    {
        if (director != null)
            director.SetPieceActive = false;
    }

    private void Update()
    {
        if (!director.IsPlaying || director.Player == null)
            return;

        Vector2 feet = Feet;
        bool climbing = On == RunRoad;
        bool onHill = enableRollingDurians && !flatLinearFinale && climbing && feet.x > hillStretch.x && feet.x < hillStretch.y;
        director.SetPieceActive = onHill || (climbing && feet.x > kingStretch.x - 6f);

        CollectNotes(feet);

        if (onHill)
        {
            rollTimer -= Time.deltaTime;
            if (rollTimer <= 0f)
            {
                rollTimer = rollInterval;
                RollWave(feet);
            }
        }

        if (!kingStarted && climbing && feet.x > kingStretch.x && kingRun.Length > 0)
        {
            kingStarted = true;
            StartCoroutine(KingChase());
        }
    }

    // ---------- Exam notes ----------

    private void CollectNotes(Vector2 feet)
    {
        for (int i = 0; i < notes.Count; i++)
        {
            SpriteRenderer page = notes[i];
            if (page == null)
                continue;

            float x = noteSpots[i].x;
            float rest = Ground(x) + noteSpots[i].y;
            page.transform.position = new Vector3(x, rest + 0.25f + Mathf.Round(Mathf.Sin(Time.time * 4f + i) * 2f) / 12f, 0f);

            // The D5 road runs under the hill, so notes up there cannot be reached from it.
            bool sameRoad = flatLinearFinale || x < road.Junction || On == PrototypeRoad.Segment.Exam;
            if (!sameRoad || Mathf.Abs(feet.x - x) > 1f || Mathf.Abs(feet.y - rest) > 0.85f)
                continue;

            notes[i] = null;
            Destroy(page.gameObject);
            found++;
            director.AddCountdownTime(secondsPerNote);
            RetroAudio.Play(RetroAudio.Coin);
            bool all = found == noteSpots.Length;
            if (all)
                director.Energy.Restore(allNotesEnergy);
            director.SpawnPopup(feet + Vector2.up * 2.3f,
                all ? flatLinearFinale ? "ALL GOLDEN NOTES! SPRINT!" : "ALL NOTES! READY FOR THE EXAM!" : $"NOTES {found}/{noteSpots.Length}  +{secondsPerNote:0} SEC", Gold, 1.3f, 3.2f);
        }
    }

    // ---------- Rolling durians ----------

    private void RollWave(Vector2 feet)
    {
        int mine = NearestLane(feet);
        rolls++;
        if (rolls == 1)
            director.SpawnPopup(feet + Vector2.up * 2.6f, "ROLLING DURIANS! CHANGE LANE!", Danger, 1.6f, 3.2f, director.Player.transform);

        // Every second wave blocks two lanes. The free one is always right next to the student.
        int free = mine == 1 ? (Random.value < 0.5f ? 0 : 2) : 1;
        for (int lane = 0; lane < Lanes.Length; lane++)
            if (rolls % 2 == 0 ? lane != free : lane == mine)
                StartCoroutine(Roll(lane));
        RetroAudio.Play(RetroAudio.Warning);
    }

    private IEnumerator Roll(int lane)
    {
        SpriteRenderer arrow = Piece("Roll Warning", director.LaneArrowSprite, Vector2.zero, 292);
        for (float t = 0f; t < rollWarning; t += Time.deltaTime)
        {
            float edge = RightEdge() - 1f;
            arrow.transform.position = new Vector3(edge, Ground(edge) + Lanes[lane] + 0.35f, 0f);
            arrow.enabled = Mathf.FloorToInt(t * 12f) % 3 != 2;
            yield return null;
        }

        Destroy(arrow.gameObject);
        float x = RightEdge() + 1.5f;
        SpriteRenderer ball = Piece(RollerName, giantDurian, Vector2.zero, Order(Lanes[lane]));
        ball.transform.SetParent(transform, true);
        bool landed = false;
        float travelled = 0f;
        while (x > LeftEdge() - 2f)
        {
            float step = rollSpeed * Time.deltaTime;
            x = road.AdvanceX(PrototypeRoad.Segment.Exam, x, -step);
            travelled += step;

            // The sprite's pivot is at the bottom, so spin it around its middle.
            const float radius = 1.05f;
            Quaternion spin = Quaternion.Euler(0f, 0f, Mathf.Round(travelled / radius * Mathf.Rad2Deg / 30f) * 30f);
            float hop = Mathf.Abs(Mathf.Sin(travelled * 1.4f)) * 0.18f;
            Vector3 middle = new Vector3(x, Ground(x) + Lanes[lane] + radius + hop, 0f);
            ball.transform.SetPositionAndRotation(middle - spin * Vector3.up * radius, spin);

            if (!landed && On == PrototypeRoad.Segment.Exam && Touches(x, Lanes[lane], 1.05f, 0.5f))
                landed = director.TryHitPlayer(rollCost, "SQUASHED!", Danger);
            yield return null;
        }

        Destroy(ball.gameObject);
    }

    // ---------- Monkey King ----------

    private IEnumerator KingChase()
    {
        SpriteRenderer king = Piece(KingName, kingRun[0], Vector2.zero, 60);
        director.SpawnPopup(Feet + Vector2.up * 2.6f, flatLinearFinale ? "THE MONKEY KING IS BACK! RUN!" : "THE MONKEY KING! DON'T STOP!", Danger, 1.8f, 3.4f, director.Player.transform);
        RetroAudio.Play(RetroAudio.Alarm);

        float gap = 12f, lane = Lanes[1], throwTimer = 0.9f, pose = 0f, clock = 0f;
        while (Feet.x < kingStretch.y)
        {
            float dt = Time.deltaTime;
            clock += dt;
            pose -= dt;

            // He keeps his distance from a running student and catches up with one who stops.
            bool running = director.PlayerRunSpeed > 3f;
            gap = running ? Mathf.MoveTowards(gap, 7f, 3f * dt) : gap - 3.5f * dt;
            if (gap < 1.2f)
            {
                director.TryHitPlayer(catchCost, "CAUGHT!", Danger);
                gap = 8f;
            }

            lane = Mathf.MoveTowards(lane, LaneOf(Feet), 1.4f * dt);
            float x = Mathf.Max(Feet.x - gap, LeftEdge() + 1.6f);
            PlaceKing(king, x, lane, clock, pose > 0f);

            throwTimer -= dt;
            if (throwTimer <= 0f)
            {
                throwTimer = throwInterval;
                pose = 0.35f;
                StartCoroutine(Throw(king.transform.position + new Vector3(1.4f, 3.2f, 0f)));
            }

            yield return null;
        }

        // Monkeys are not allowed in the exam hall, or on the graduation stage.
        director.SpawnPopup(king.transform.position + Vector3.up * 4f, 
            flatLinearFinale ? "NO MONKEYS ON STAGE! CONGRATS!" : "NO MONKEYS IN THE EXAM!", Gold, 1.6f, 3f, king.transform);
        float back = king.transform.position.x;
        king.flipX = true;
        while (king != null && back > LeftEdge() - 3f)
        {
            clock += Time.deltaTime;
            back -= 6f * Time.deltaTime;
            PlaceKing(king, back, lane, clock, false);
            yield return null;
        }

        if (king != null)
            Destroy(king.gameObject);
    }

    private void PlaceKing(SpriteRenderer king, float x, float lane, float clock, bool throwing)
    {
        king.sprite = throwing && kingThrow != null ? kingThrow : kingRun[Mathf.FloorToInt(clock * 8f) % kingRun.Length];
        king.transform.position = new Vector3(x, Ground(x) + lane, 0f);
        king.sortingOrder = Order(lane);
    }

    private IEnumerator Throw(Vector3 from)
    {
        // Lands where the student is heading, so changing lane or speed avoids it.
        Vector2 feet = Feet;
        float lane = Mathf.Clamp(LaneOf(feet), Lanes[0], Lanes[2]);
        float x = Mathf.Min(feet.x + director.PlayerRunSpeed * throwFlight, kingStretch.y + 1f);
        Vector2 target = new Vector2(x, Ground(x) + lane);

        SpriteRenderer ring = Piece(ShotName, director.ShadowSprite, target, -20);
        ring.color = new Color(1f, 0.15f, 0.15f, 0.85f);
        SpriteRenderer fruit = Piece("Thrown Durian", smallDurian, from, 200);
        RetroAudio.Play(RetroAudio.Whoosh);

        for (float t = 0f; t < throwFlight; t += Time.deltaTime)
        {
            float f = t / throwFlight;
            Vector3 at = Vector3.Lerp(from, target, f) + Vector3.up * (Mathf.Sin(f * Mathf.PI) * 3f);
            fruit.transform.position = at;
            ring.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1.4f, f);
            yield return null;
        }

        if (Touches(x, lane, 0.95f, 0.5f))
            director.TryHitPlayer(throwCost, "DURIAN!", Danger);
        director.SpawnBurstParticles(director.DustPuffSprite, target, 5, Color.white);
        Destroy(ring.gameObject);
        Destroy(fruit.gameObject);
    }

    // ---------- Helpers ----------

    private SpriteRenderer Piece(string pieceName, Sprite sprite, Vector2 at, int order)
    {
        var go = new GameObject(pieceName);
        go.transform.SetParent(transform, true);
        go.transform.position = at;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private float Ground(float x) => road.Elevation(RunRoad, x);
    private float LaneOf(Vector2 feet) => road.LaneOffset(On, feet);
    private static int Order(float lane) => 50 - Mathf.RoundToInt(lane * 10f);

    private bool Touches(float x, float lane, float reachX, float reachLane)
    {
        Vector2 feet = Feet;
        return Mathf.Abs(feet.x - x) < reachX && Mathf.Abs(LaneOf(feet) - lane) < reachLane;
    }

    private int NearestLane(Vector2 feet)
    {
        int best = 0;
        for (int i = 1; i < Lanes.Length; i++)
            if (Mathf.Abs(LaneOf(feet) - Lanes[i]) < Mathf.Abs(LaneOf(feet) - Lanes[best]))
                best = i;
        return best;
    }

    private static float RightEdge() => Camera.main.transform.position.x + Camera.main.orthographicSize * Camera.main.aspect;
    private static float LeftEdge() => Camera.main.transform.position.x - Camera.main.orthographicSize * Camera.main.aspect;
}
