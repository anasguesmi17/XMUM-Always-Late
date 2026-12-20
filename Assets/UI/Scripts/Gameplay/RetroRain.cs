using UnityEngine;

// Pixel-art rain for a level: two sheets of falling streaks that follow the camera, splashes on the
// road and a soft flash of distant lightning. It only shows while PlayerEnergy.IsRaining is true, so
// it follows whatever weather system switches the rain on or off. It never changes the game rules.
[DefaultExecutionOrder(100)]
public sealed class RetroRain : MonoBehaviour
{
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private SpriteRenderer[] sheets = new SpriteRenderer[0];   // far, near
    [SerializeField] private float[] fallSpeeds = { 14f, 22f };
    [SerializeField] private float tileSize = 8f;                              // world size of one rain tile
    [SerializeField] private float slant = 0.3f;                               // sideways drift per unit fallen
    [SerializeField] private SpriteRenderer[] splashes = new SpriteRenderer[0];
    [SerializeField] private Sprite[] splashFrames = new Sprite[0];
    [SerializeField] private Vector2 ground = new Vector2(-3.9f, 1.2f);
    [SerializeField] private SpriteRenderer lightning;

    private const float SplashFrame = 0.07f;
    private float[] splashClock;
    private float strength, fall, nextFlash, flash;
    private Camera view;

    private void Awake()
    {
        view = Camera.main;
        splashClock = new float[splashes.Length];
        for (int i = 0; i < splashClock.Length; i++)
            splashClock[i] = Random.Range(0f, 0.6f);
        nextFlash = Random.Range(8f, 14f);
    }

    private void LateUpdate()
    {
        if (view == null)
            return;

        float dt = Time.deltaTime;
        bool raining = energy != null && energy.IsRaining;
        strength = Mathf.MoveTowards(strength, raining ? 1f : 0f, dt * 1.5f);
        fall += dt;

        // Each sheet slides by less than one tile and then starts again, which looks endless.
        Vector2 eye = view.transform.position;
        for (int i = 0; i < sheets.Length; i++)
        {
            float fallen = fall * fallSpeeds[i % fallSpeeds.Length];
            float down = Mathf.Repeat(fallen + eye.y, tileSize);
            float across = Mathf.Repeat(fallen * slant + eye.x, tileSize);
            float halfHeight = sheets[i].size.y * 0.5f;                        // sprites hang from their bottom edge
            sheets[i].transform.position = new Vector3(eye.x - across, eye.y - down - halfHeight + tileSize * 0.5f, 0f);
            SetAlpha(sheets[i], strength);
        }

        MoveSplashes(eye, dt);
        Lightning(eye, dt, raining);
    }

    private void MoveSplashes(Vector2 eye, float dt)
    {
        float halfWidth = view.orthographicSize * view.aspect + 1f;
        for (int i = 0; i < splashes.Length; i++)
        {
            splashClock[i] += dt;
            int frame = splashClock[i] < 0f ? -1 : Mathf.FloorToInt(splashClock[i] / SplashFrame);
            if (frame >= splashFrames.Length)
            {
                splashClock[i] = -Random.Range(0.05f, 0.35f);
                splashes[i].transform.position = new Vector3(eye.x + Random.Range(-halfWidth, halfWidth),
                    Random.Range(ground.x, ground.y), 0f);
                frame = -1;
            }

            splashes[i].enabled = frame >= 0 && strength > 0.5f;
            if (frame >= 0)
                splashes[i].sprite = splashFrames[frame];
        }
    }

    // One slow, gentle fade every now and then (no strobing).
    private void Lightning(Vector2 eye, float dt, bool raining)
    {
        if (lightning == null)
            return;
        nextFlash -= dt;
        if (raining && nextFlash <= 0f)
        {
            flash = 0.4f;
            nextFlash = Random.Range(14f, 24f);
        }

        flash = Mathf.MoveTowards(flash, 0f, dt * 0.5f);
        lightning.transform.position = new Vector3(eye.x, eye.y - 15f, 0f);
        SetAlpha(lightning, flash);
    }

    private static void SetAlpha(SpriteRenderer target, float alpha)
    {
        Color c = target.color;
        c.a = alpha;
        target.color = c;
        target.enabled = alpha > 0.01f;
    }
}
