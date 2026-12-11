using UnityEngine;
using UnityEngine.UI;

// Placeholder weather presentation. Member 3 can set PlayerEnergy.IsRaining from the final weather system.
public sealed class PrototypeRain : MaskableGraphic
{
    [SerializeField] private PlayerEnergy energy;
    private float fall;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
        if (energy != null)
            energy.IsRaining = true;
    }

    protected override void OnDisable()
    {
        if (energy != null)
            energy.IsRaining = false;
        base.OnDisable();
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f)
            return;

        fall = Mathf.Repeat(fall + Time.deltaTime * 0.68f, 1f);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect area = GetPixelAdjustedRect();
        for (int i = 0; i < 82; i++)
        {
            float x = area.xMin + Mathf.Repeat(i * 0.6180339f, 1f) * area.width;
            float y = area.yMin + Mathf.Repeat(i * 0.371113f - fall, 1f) * area.height;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, y), color, Vector2.zero);
            mesh.AddVert(new Vector3(x + 1.5f, y), color, Vector2.zero);
            mesh.AddVert(new Vector3(x + 8.5f, y + 24f), color, Vector2.zero);
            mesh.AddVert(new Vector3(x + 7f, y + 24f), color, Vector2.zero);
            mesh.AddTriangle(first, first + 2, first + 1);
            mesh.AddTriangle(first, first + 3, first + 2);
        }
    }
}

