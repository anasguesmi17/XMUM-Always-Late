using System.Collections.Generic;
using UnityEngine;

// Shows the way to the D5 e-scooter: a message before the fork, arrows on the D5 road and a bouncing marker
// over the scooter. Once the student is riding, the arrows point up the ramp to the hill instead.
public sealed class RetroScooterGuide : MonoBehaviour
{
    [SerializeField] private Sprite chevron;
    [SerializeField] private Sprite marker;
    [SerializeField] private float announceAt = 92f;

    private const float RoadMiddle = -1.3f;

    private readonly List<SpriteRenderer> toScooter = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> upRamp = new List<SpriteRenderer>();
    private ObstacleDirector director;
    private PrototypeRoad road;
    private PrototypeScooter scooter;
    private TestPlayerMovement movement;
    private SpriteRenderer pin, glow;
    private RetroToast banner;
    private Vector3 parked;
    private bool announced, rampAnnounced;

    public void Configure(Sprite arrowArt, Sprite markerArt)
    {
        chevron = arrowArt;
        marker = markerArt;
    }

    private void Start()
    {
        director = ObstacleDirector.Instance;
        road = director != null ? director.Road : null;
        scooter = FindObjectOfType<PrototypeScooter>();
        if (road == null || director.Player == null || scooter == null)
        {
            enabled = false;
            return;
        }

        movement = director.Player.GetComponent<TestPlayerMovement>();
        banner = FindObjectOfType<RetroToast>();
        parked = scooter.transform.position;
        for (float x = road.Junction + 1.8f; x < parked.x - 1.5f; x += 1.6f)
            toScooter.Add(Arrow(x));
        for (float x = parked.x + 1.4f; x < road.RampEnd - 0.5f; x += 1.5f)
            upRamp.Add(Arrow(x));
        pin = Piece("Scooter Marker", marker, 290);
        glow = Piece("Scooter Glow", director.ShadowSprite, -24);
        glow.transform.position = parked;
    }

    private void Update()
    {
        bool playing = director.IsPlaying && director.Player != null;
        float x = playing ? director.Player.transform.position.x : 0f;
        PrototypeRoad.Segment on = movement != null ? movement.Segment : PrototypeRoad.Segment.Approach;
        bool riding = GameManager.Instance != null && GameManager.Instance.HasScooter;
        bool wanted = playing && !riding && on != PrototypeRoad.Segment.Exam;      // no way down from the hill
        bool leaving = playing && riding && on == PrototypeRoad.Segment.Parking;

        Flow(toScooter, wanted);
        Flow(upRamp, leaving);

        float beat = Time.time * 5f;
        pin.enabled = wanted && !scooter.CanMount;                                 // then "E: RIDE!" takes its place
        pin.transform.position = parked + new Vector3(0f, 1.6f + Mathf.Round(Mathf.Abs(Mathf.Sin(beat)) * 5f) / 12f, 0f);
        glow.enabled = wanted;
        glow.color = new Color(1f, 0.82f, 0.2f, 0.45f + 0.35f * Mathf.Sin(beat));
        glow.transform.localScale = Vector3.one * (2f + 0.25f * Mathf.Sin(beat));

        if (wanted && !announced && x > announceAt)
        {
            announced = true;
            Say("FREE E-SCOOTER AHEAD! GO DOWN AT THE FORK");
        }

        if (leaving && !rampAnnounced)
        {
            rampAnnounced = true;
            Say("SCOOTER COLLECTED! KEEP RIGHT, UP THE RAMP");
        }
    }

    // The banner at the top is easier to read than letters floating over the scenery.
    private void Say(string text)
    {
        if (banner != null)
            banner.Show(text, RetroPalette.Yellow, RetroPalette.Ink, true);
    }

    // The arrows light up one after another, so they seem to run in the right direction.
    private static void Flow(List<SpriteRenderer> arrows, bool visible)
    {
        for (int i = 0; i < arrows.Count; i++)
        {
            arrows[i].enabled = visible;
            float lit = Mathf.Repeat(Time.time * 6f - i, 4f) < 1.5f ? 1f : 0.4f;
            arrows[i].color = new Color(1f, 1f, 1f, lit);
        }
    }

    private SpriteRenderer Arrow(float x)
    {
        SpriteRenderer arrow = Piece("Road Arrow", chevron, -28);
        arrow.transform.SetPositionAndRotation(
            new Vector3(x, road.Elevation(PrototypeRoad.Segment.Parking, x) + RoadMiddle - 0.5f, 0f),
            Quaternion.Euler(0f, 0f, x > road.RampStart ? road.SlopeAngle(PrototypeRoad.Segment.Parking, x) : 0f));
        return arrow;
    }

    private SpriteRenderer Piece(string pieceName, Sprite sprite, int order)
    {
        var renderer = new GameObject(pieceName).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, true);
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.enabled = false;
        return renderer;
    }
}
