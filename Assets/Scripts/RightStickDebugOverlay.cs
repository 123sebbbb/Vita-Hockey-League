using UnityEngine;

public class RightStickDebugOverlay : MonoBehaviour
{
    [Header("Ownership")]
    public player ownerPlayer;
    public bool onlyWhenControlled = true;
    public string horizontalAxis = "Right Stick Horizontal";
    public string verticalAxis = "Right Stick Vertical";
    public float boxSize = 140f;
    public Vector2 topLeftOffset = new Vector2(20f, 20f);

    private float rawX;
    private float rawY;

    void Awake()
    {
        if (ownerPlayer == null)
        {
            ownerPlayer = GetComponentInParent<player>();
        }
    }

    void Update()
    {
        if (onlyWhenControlled && ownerPlayer != null && !ownerPlayer.isControlled)
        {
            rawX = 0f;
            rawY = 0f;
            return;
        }

        rawX = SafeGetAxis(horizontalAxis);
        rawY = SafeGetAxis(verticalAxis);
    }

    void OnGUI()
    {
        float radius = boxSize * 0.5f;
        Vector2 center = topLeftOffset + new Vector2(radius, radius);

        // Outer deadzone/range box
        GUI.Box(new Rect(topLeftOffset.x, topLeftOffset.y, boxSize, boxSize), "");

        // Center crosshair lines
        GUI.Box(new Rect(center.x - 1f, topLeftOffset.y, 2f, boxSize), "");
        GUI.Box(new Rect(topLeftOffset.x, center.y - 1f, boxSize, 2f), "");

        // Knob position (flip Y on screen since GUI Y increases downward)
        float knobSize = 18f;
        float knobX = center.x + (rawX * (radius - knobSize * 0.5f)) - (knobSize * 0.5f);
        float knobY = center.y - (rawY * (radius - knobSize * 0.5f)) - (knobSize * 0.5f);
        GUI.Button(new Rect(knobX, knobY, knobSize, knobSize), "");

        // Numeric readout (C# 4.0 compatible)
        string labelText = string.Format(
            "X: {0:F2}   Y: {1:F2}\nAxes: {2} / {3}",
            rawX,
            rawY,
            horizontalAxis,
            verticalAxis
        );

        GUI.Label(
            new Rect(topLeftOffset.x, topLeftOffset.y + boxSize + 6f, 260f, 45f),
            labelText
        );
    }

    private float SafeGetAxis(string axisName)
    {
        if (string.IsNullOrEmpty(axisName))
        {
            return 0f;
        }

        try
        {
            return Input.GetAxis(axisName);
        }
        catch
        {
            return 0f;
        }
    }
}