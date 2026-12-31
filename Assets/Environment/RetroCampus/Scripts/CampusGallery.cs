using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CampusGallery : MonoBehaviour
{
    public static readonly float[] Stops = { 0, 24, 44, 62, 80, 100, 120, 136, 146, 154, 167, 178 };
    public static readonly int[] Prefabs = { 0, 1, 2, 3, 4, 5, 6, 9, 10, 11, 12, 13 };
    static readonly string[] Titles = {
        "Furong Bridge  /  Furong Lake", "LY5  /  Lingyun Residence",
        "D5 Hostel  /  D6 Cai Fan", "Boulevard Guardhouse",
        "A3 Great Hall  /  LINC & Kopi", "B1  /  Clinic & Maybank", "LY3  /  Exam Hall",
        "Mamak  /  Late-night supper", "Night lamp  /  Lit footpath",
        "LY5  /  Forgotten laptop", "A3  /  Graduation stage", "Graduation arch"
    };

    Camera lens;
    float target, position;
    int stop;

    void Awake()
    {
        lens = GetComponent<Camera>();
        target = position = transform.position.x;
        FindNearestStop();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float direction = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                        - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        if (direction != 0) target = position + direction * dt * 13;
        if (Input.GetKeyDown(KeyCode.Space)) target = Stops[(stop + 1) % Stops.Length];
        for (int i = 0; i < Mathf.Min(9, Stops.Length); i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) target = Stops[i];

        target = Mathf.Clamp(target, 0, Stops[Stops.Length - 1]);
        position = Mathf.MoveTowards(position, target, dt * 38);
        transform.position = new Vector3(Mathf.Round(position * 12) / 12, transform.position.y, -10);
        FindNearestStop();
        lens.orthographicSize = Mathf.Clamp(lens.orthographicSize - Input.mouseScrollDelta.y, 4, 10);
    }

    void FindNearestStop()
    {
        for (int i = 0; i < Stops.Length; i++)
            if (Mathf.Abs(Stops[i] - position) < Mathf.Abs(Stops[stop] - position)) stop = i;
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.width / 65, 12, 22), fontStyle = FontStyle.Bold };
        GUI.Box(new Rect(0, Screen.height - 62, Screen.width, 62),
            "XMUM   " + (stop + 1) + " / " + Stops.Length + "     " + Titles[stop] +
            "\nA / D or arrows to pan    |    1-9 shortcuts    |    Space for next    |    Scroll to zoom", style);
    }
}
