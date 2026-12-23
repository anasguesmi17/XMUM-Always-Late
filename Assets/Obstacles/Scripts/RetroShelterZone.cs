using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Covered Bus-Stop / Walkway Rain Shelter for Level 2 (and ObstacleTest showcase).
/// Sets PlayerEnergy.IsSheltered = true, pops "SHELTERED! +ENERGY", and registers its roof bounds
/// with RetroWeatherController so diagonal pixel rain streaks physically clip at the shelter roof!
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class RetroShelterZone : MonoBehaviour
{
    private static readonly List<RetroShelterZone> ActiveShelters = new List<RetroShelterZone>();
    public static IReadOnlyList<RetroShelterZone> Shelters => ActiveShelters;

    [Header("Shelter Roof Clipping Geometry (Local Offset from Trigger)")]
    [SerializeField, Min(1f)] private float roofWidth = 4.6f;
    [SerializeField] private float roofEaveOffsetY = 2.05f;
    [SerializeField] private float dryFloorBottomOffsetY = -1.35f;

    [Header("Feedback")]
    [SerializeField] private string shelteredPopupText = "SHELTERED! +ENERGY";
    [SerializeField, Min(0.5f)] private float popupCooldownSeconds = 2.2f;
    [SerializeField] private SpriteRenderer optionalRoofRenderer;

    private readonly HashSet<Collider2D> playerContacts = new HashSet<Collider2D>();
    private BoxCollider2D shelterTrigger;
    private float nextPopupAllowedTime;
    private bool playerCurrentlyInside;

    public bool IsPlayerInside => playerCurrentlyInside;

    public Rect WorldDryZone
    {
        get
        {
            Vector3 p = transform.position;
            float halfW = roofWidth * 0.5f;
            float minY = p.y + dryFloorBottomOffsetY;
            float maxY = p.y + roofEaveOffsetY;
            return Rect.MinMaxRect(p.x - halfW, minY, p.x + halfW, maxY);
        }
    }

    public float RoofWorldY => transform.position.y + roofEaveOffsetY;

    private void Awake()
    {
        shelterTrigger = GetComponent<BoxCollider2D>();
        shelterTrigger.isTrigger = true;
    }

    private void OnEnable()
    {
        if (!ActiveShelters.Contains(this))
            ActiveShelters.Add(this);
    }

    private void OnDisable()
    {
        ActiveShelters.Remove(this);
        if (playerCurrentlyInside)
            SetPlayerShelteredState(false);
        playerContacts.Clear();
    }

    public bool ClipsRainPoint(Vector2 worldPos)
    {
        Rect dry = WorldDryZone;
        return worldPos.x >= dry.xMin && worldPos.x <= dry.xMax &&
               worldPos.y <= dry.yMax && worldPos.y >= dry.yMin - 1.5f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        playerContacts.RemoveWhere(c => c == null || !c.isActiveAndEnabled);
        playerContacts.Add(other);
        if (!playerCurrentlyInside)
        {
            playerCurrentlyInside = true;
            ApplyShelterToPlayer(player, true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!playerContacts.Remove(other))
            return;

        playerContacts.RemoveWhere(c => c == null || !c.isActiveAndEnabled);
        if (playerContacts.Count == 0 && playerCurrentlyInside)
        {
            playerCurrentlyInside = false;
            ObjectivePlayer player = other != null ? other.GetComponentInParent<ObjectivePlayer>() : null;
            ApplyShelterToPlayer(player, false);
        }
    }

    private void ApplyShelterToPlayer(ObjectivePlayer player, bool sheltered)
    {
        if (player == null)
        {
            ObstacleDirector dir = ObstacleDirector.Instance;
            player = dir != null ? dir.Player : FindObjectOfType<ObjectivePlayer>();
        }

        if (player != null && player.TryGetComponent(out PlayerEnergy energy))
            energy.IsSheltered = sheltered;

        if (optionalRoofRenderer != null)
            optionalRoofRenderer.color = sheltered ? new Color(1f, 1f, 1f, 0.94f) : Color.white;

        if (sheltered && Time.time >= nextPopupAllowedTime && player != null)
        {
            nextPopupAllowedTime = Time.time + popupCooldownSeconds;
            ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxCoin, ObstacleFeedbackBridge.SfxSelect);

            ObstacleDirector director = ObstacleDirector.Instance;
            if (director != null)
                director.SpawnPopup(
                    player.transform.position + Vector3.up * 2.2f,
                    shelteredPopupText,
                    ObstaclePalette.Green,
                    1.05f,
                    3.6f,
                    player.transform);
        }
    }

    private void SetPlayerShelteredState(bool sheltered)
    {
        playerCurrentlyInside = sheltered;
        ObstacleDirector dir = ObstacleDirector.Instance;
        ObjectivePlayer player = dir != null ? dir.Player : FindObjectOfType<ObjectivePlayer>();
        if (player != null && player.TryGetComponent(out PlayerEnergy energy))
            energy.IsSheltered = sheltered;
    }
}
