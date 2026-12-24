using TMPro;
using UnityEngine;

public sealed class JunctionDetourPrompt : MonoBehaviour
{
    [SerializeField] private ObjectivePlayer player;
    [SerializeField] private GameManager manager;
    [SerializeField] private TestPlayerMovement prototypeMovement;
    [SerializeField] private Rect localArea = new Rect(-7, -2, 7, 4);
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private float height = 5f;
    [SerializeField, TextArea] private string message =
        "D5 JUNCTION\n[RIGHT: STRAIGHT TO LY3 - STEEP UPHILL]\n[E / DOWN: D5 PARKING DETOUR - FREE E-SCOOTER!]";

    private TextMeshPro label;

    private void Awake()
    {
        var sign = new GameObject("D5 route sign", typeof(RectTransform));
        sign.transform.SetParent(transform, false);
        label = sign.AddComponent<TextMeshPro>();
        label.font = font != null ? font : TMP_Settings.defaultFontAsset;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.fontSize = 3;
        label.lineSpacing = 60;
        label.sortingOrder = 202;
        int title = message.IndexOf('\n');
        label.text = title < 0 ? message
            : "<color=#FFE276>" + message.Substring(0, title) + "</color>" + message.Substring(title);

        // A solid board behind the text. (Highlight tags are drawn over the letters and hid them.)
        Vector2 size = label.GetPreferredValues(label.text, 100f, 100f);
        label.rectTransform.sizeDelta = size;
        AddBoard(sign.transform, size + new Vector2(1.3f, 1.1f), new Color32(0xF4, 0xE9, 0xC9, 0xFF), 200);
        AddBoard(sign.transform, size + new Vector2(1.05f, 0.85f), new Color32(0x10, 0x16, 0x2B, 0xFF), 201);
        sign.SetActive(false);
    }

    private static void AddBoard(Transform parent, Vector2 size, Color color, int order)
    {
        var board = new GameObject("Board").AddComponent<SpriteRenderer>();
        board.transform.SetParent(parent, false);
        board.transform.localScale = new Vector3(size.x, size.y, 1f);
        Texture2D white = Texture2D.whiteTexture;
        board.sprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
        board.color = color;
        board.sortingOrder = order;
    }

    private void LateUpdate()
    {
        bool show = player != null && player.isActiveAndEnabled && manager != null &&
            manager.CurrentState == GameManager.GameState.Playing && !manager.HasScooter &&
            (prototypeMovement == null || prototypeMovement.Segment != PrototypeRoad.Segment.Parking) &&
            localArea.Contains((Vector2)transform.InverseTransformPoint(player.transform.position));
        label.gameObject.SetActive(show);
        if (!show) return;

        Vector3 position = transform.TransformPoint(new Vector3(localArea.center.x, localArea.center.y + height));
        Camera view = Camera.main;
        if (view != null && view.orthographic)
        {
            float room = Mathf.Max(0, view.orthographicSize * view.aspect - 10);
            position.x = Mathf.Clamp(position.x, view.transform.position.x - room, view.transform.position.x + room);
        }
        label.transform.position = position;
    }

    private void OnDisable()
    {
        if (label != null) label.gameObject.SetActive(false);
    }
}
