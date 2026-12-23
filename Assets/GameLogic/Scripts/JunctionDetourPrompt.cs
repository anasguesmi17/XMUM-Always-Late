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
        label.rectTransform.sizeDelta = new Vector2(19, 3);
        label.enableWordWrapping = false;
        label.enableAutoSizing = true;
        label.fontSizeMin = 2;
        label.fontSizeMax = 5;
        label.lineSpacing = 10;
        label.sortingOrder = 200;
        sign.SetActive(false);
        label.text = "<mark=#10162BFA><color=#FFE276>" +
            message.Replace("\n", "</color></mark>\n<mark=#10162BFA><color=#FFFFFF>") +
            "</color></mark>";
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
