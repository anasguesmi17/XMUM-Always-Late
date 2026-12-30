using UnityEngine;

/// <summary>
/// Member 2 - graduation cap (mortarboard and gold tassel) for Level 5, Graduation Day.
/// The cap is a child sprite that follows the student's head in every animation frame.
/// PlayerRuntimeInstaller adds it only when a scene called "Level5" loads. In PlayerTest press C.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)] // after PlayerAnimationController has placed the body this frame
public sealed class GraduationCap : MonoBehaviour
{
    private const float PixelsPerUnit = 12f;
    private const float SinkPixels = 3f; // how far the cap sits down over the hair

    private SpriteRenderer body;
    private SpriteRenderer cap;

    public static GraduationCap Install(GameObject player)
    {
        if (!player.TryGetComponent(out GraduationCap graduation))
            graduation = player.AddComponent<GraduationCap>();
        graduation.enabled = true;
        return graduation;
    }

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        PlayerArtLibrary library = PlayerArtLibrary.Load();
        var child = new GameObject("Graduation Cap");
        child.transform.SetParent(transform, false);
        cap = child.AddComponent<SpriteRenderer>();
        cap.sprite = library != null ? library.graduationCap : null;
    }

    private void OnEnable() => cap.enabled = true;

    private void OnDisable()
    {
        if (cap != null) cap.enabled = false;
    }

    private void LateUpdate()
    {
        Vector2 head = HeadTop(body.sprite);
        float side = body.flipX ? -1f : 1f;
        cap.transform.localPosition = new Vector3(head.x * side, head.y - SinkPixels, 0f) / PixelsPerUnit;
        cap.flipX = body.flipX;
        cap.color = body.color; // flashes and blinks together with the student after a hit
        cap.sortingLayerID = body.sortingLayerID;
        cap.sortingOrder = body.sortingOrder + 1;
    }

    /// <summary>Top of the hair in pixels, measured from the feet pivot of each student frame.</summary>
    private static Vector2 HeadTop(Sprite sprite)
    {
        switch (sprite != null ? sprite.name : "")
        {
            case "Student_Idle_1": return new Vector2(0f, 22f);
            case "Student_Dizzy_0": return new Vector2(-1f, 23f);
            case "Student_Dizzy_1": return new Vector2(1f, 23f);
            case "Student_Breathing_0": return new Vector2(4f, 20f);
            case "Student_Breathing_1": return new Vector2(4f, 19f);
            case "Student_Collapsed_0":
            case "Student_Collapsed_1": return new Vector2(-1f, 12f);
            case "Student_Riding_0": return new Vector2(-0.5f, 23f);
            case "Student_Riding_1": return new Vector2(-0.5f, 22f);
            case "Student_Sprint_0":
            case "Student_Sprint_1":
            case "Student_Sprint_2":
            case "Student_Sprint_3": return new Vector2(2f, 23f);
            default: return new Vector2(0f, 23f);
        }
    }
}
