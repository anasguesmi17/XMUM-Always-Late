using UnityEngine;

public sealed class PrototypeRoad : MonoBehaviour
{
    public enum Segment { Approach, Parking, Exam }

    [SerializeField] private bool linearRoute;
    [SerializeField] private Vector2 worldLimits = new Vector2(0, 217);
    [SerializeField] private float start = 9.2f;
    [SerializeField] private float junction = 109.2f;
    [SerializeField] private float parkingEnd = 123.2f;
    [SerializeField] private float hillEnd = 153.2f;
    [SerializeField] private float hillRise = 19f;
    [SerializeField] private float finish = 206.2f;
    [SerializeField] private float examEnd = 211.2f;
    [SerializeField] private Vector2 lanes = new Vector2(-1.45f, 0.25f);

    public Vector2 WorldLimits => worldLimits;
    public float Junction => junction;
    public float HillEnd => hillEnd;
    public float Finish => finish;
    public bool AtJunction(float x) => !linearRoute && x >= junction - 7f && x <= junction;
    private float HillGradient => hillRise / (hillEnd - junction);
    private float HillXFactor => 1f / Mathf.Sqrt(1f + HillGradient * HillGradient);

    public Vector2 Limits(Segment segment)
    {
        if (linearRoute)
            return new Vector2(start, examEnd);

        switch (segment)
        {
            case Segment.Parking: return new Vector2(junction, parkingEnd);
            case Segment.Exam: return new Vector2(junction, examEnd);
            default: return new Vector2(start, junction);
        }
    }

    public float Elevation(Segment segment, float x) =>
        segment == Segment.Exam ? Mathf.Clamp((x - junction) * HillGradient, 0f, hillRise) : 0f;

    public float LaneOffset(Segment segment, Vector2 position) => position.y - Elevation(segment, position.x);

    public Vector2 Step(Vector2 position, ref Segment segment, Vector2 input, float distance, float laneSpeed, bool parkingRequested = false)
    {
        float lane = LaneOffset(segment, position);
        float x = AdvanceX(segment, position.x, input.x * distance);

        if (!linearRoute && segment == Segment.Approach && input.x > 0f && x >= junction)
        {
            segment = parkingRequested || input.y < -0.35f ? Segment.Parking : Segment.Exam;
            x = junction;
        }
        else if (segment != Segment.Approach && input.x < 0f && x <= junction)
        {
            segment = Segment.Approach;
            x = junction;
        }

        Vector2 limits = Limits(segment);
        x = Mathf.Clamp(x, limits.x, limits.y);
        lane = Mathf.Clamp(lane + input.y * distance * laneSpeed, lanes.x, lanes.y);
        return new Vector2(x, Elevation(segment, x) + lane);
    }

    public float AdvanceX(Segment segment, float x, float distance)
    {
        if (segment != Segment.Exam)
            return x + distance;

        // Convert distance along the ramp to its horizontal component, including steps crossing the crest.
        float relative = x - junction;
        float rampWidth = hillEnd - junction;
        float rampLength = rampWidth / HillXFactor;
        float along = relative <= rampWidth ? relative / HillXFactor : rampLength + relative - rampWidth;
        along += distance;
        return junction + (along <= rampLength ? along * HillXFactor : rampWidth + along - rampLength);
    }

    public float Progress(Segment segment, float x)
    {
        if (linearRoute)
            return Mathf.InverseLerp(start, finish, x);

        float rampLength = (hillEnd - junction) / HillXFactor;
        float routeLength = junction - start + rampLength + finish - hillEnd;
        float examDistance = Mathf.Min(x - junction, hillEnd - junction) / HillXFactor +
            Mathf.Max(0f, x - hillEnd);
        float distance = segment == Segment.Exam ? junction - start + examDistance :
            Mathf.Min(x, junction) - start;
        return Mathf.Clamp01(distance / routeLength);
    }
}

