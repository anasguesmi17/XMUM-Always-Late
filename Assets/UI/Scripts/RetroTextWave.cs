using TMPro;
using UnityEngine;

// Makes each letter of a title bounce in a wave, one after another, in pixel steps.
[RequireComponent(typeof(TMP_Text))]
public sealed class RetroTextWave : MonoBehaviour
{
    [SerializeField] private float height = 12f;
    [SerializeField] private float speed = 6f;
    [SerializeField] private float letterDelay = 0.45f;
    [SerializeField] private float step = 4f;

    private TMP_Text text;

    public void Configure(float waveHeight, float waveSpeed, float delayPerLetter, float pixelStep)
    {
        height = waveHeight;
        speed = waveSpeed;
        letterDelay = delayPerLetter;
        step = pixelStep;
    }

    private void Awake() => text = GetComponent<TMP_Text>();

    private void LateUpdate()
    {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;
        float time = Time.unscaledTime * speed;

        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo character = info.characterInfo[i];
            if (!character.isVisible)
                continue;

            // Only the top half of the wave lifts a letter, so letters hop up and land again.
            float wave = Mathf.Max(0f, Mathf.Sin(time - i * letterDelay));
            float lift = Mathf.Round(wave * height / step) * step;
            Vector3[] vertices = info.meshInfo[character.materialReferenceIndex].vertices;
            for (int v = 0; v < 4; v++)
                vertices[character.vertexIndex + v].y += lift;
        }

        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
}
