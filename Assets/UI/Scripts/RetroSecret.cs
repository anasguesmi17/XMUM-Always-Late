using UnityEngine;
using UnityEngine.EventSystems;

// A hidden clickable thing on the main menu or in the bedroom. Clicking it makes it jump and say something,
// and counts towards the secrets found (see RetroSecretHost).
public sealed class RetroSecret : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private string id = "secret";
    [SerializeField] private string[] lines = new string[0];
    [SerializeField] private string[] nightLines = new string[0];       // used at night when there are any
    [SerializeField] private string sound = "Pop";
    [SerializeField] private bool changesTime;

    private Vector3 scale;
    private float bounce;
    private int said;

    public string Id => id;
    public string Sound => sound;
    public bool ChangesTime => changesTime;

    public void Configure(string secretId, string effect, bool switchesTime, string[] says, string[] saysAtNight = null)
    {
        id = secretId;
        sound = effect;
        changesTime = switchesTime;
        lines = says;
        nightLines = saysAtNight ?? new string[0];
    }

    public string NextLine(bool night)
    {
        string[] from = night && nightLines.Length > 0 ? nightLines : lines;
        return from.Length == 0 ? "" : from[said++ % from.Length];
    }

    private void Awake() => scale = transform.localScale;

    public void OnPointerClick(PointerEventData click)
    {
        bounce = 1f;
        GetComponentInParent<RetroSecretHost>().Found(this);
    }

    private void Update()
    {
        if (bounce <= 0f)
            return;
        bounce = Mathf.Max(0f, bounce - Time.unscaledDeltaTime * 3f);
        transform.localScale = scale * (1f + 0.25f * Mathf.Sin(bounce * Mathf.PI));
    }
}
