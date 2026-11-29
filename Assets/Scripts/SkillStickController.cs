using UnityEngine;

public class SkillStickController : MonoBehaviour
{
    [Header("Ownership")]
    public player ownerPlayer;

    [Header("Range & Feel")]
    public float maxSwingAngle = 55f;
    public float maxReachForward = 0.3f;
    public float maxPullBack = 0.2f;
    public float maxSideShift = 0.25f;
    public float smoothSpeed = 16f;
    public bool isLeftHanded = false;
#if UNITY_PSP2
    public bool invertVitaVertical = false;
#endif

    [Header("Input Axes")]
    public string horizontalAxis = "Right Stick Horizontal";
    public string verticalAxis = "Right Stick Vertical";

    [Header("PC Fallback (when Right Stick axis is unused)")]
    public bool allowArrowKeysFallback = true;

    private Vector3 startLocalPos;
    private Quaternion startLocalRot;

    void Awake()
    {
        if (ownerPlayer == null)
        {
            ownerPlayer = GetComponentInParent<player>();
        }
    }

    void Start()
    {
        startLocalPos = transform.localPosition;
        startLocalRot = transform.localRotation;
    }

    void Update()
    {
        if (ownerPlayer != null && !ownerPlayer.isControlled)
        {
            transform.localRotation = Quaternion.Slerp(transform.localRotation, startLocalRot, Time.deltaTime * smoothSpeed);
            transform.localPosition = Vector3.Lerp(transform.localPosition, startLocalPos, Time.deltaTime * smoothSpeed);
            return;
        }

        float stickX = SafeGetAxis(horizontalAxis);
        float stickY = SafeGetAxis(verticalAxis);

#if UNITY_PSP2
        if (invertVitaVertical)
        {
            stickY = -stickY;
        }
#endif

        if (allowArrowKeysFallback && Mathf.Abs(stickX) < 0.01f && Mathf.Abs(stickY) < 0.01f)
        {
            if (Input.GetKey(KeyCode.LeftArrow)) stickX -= 1f;
            if (Input.GetKey(KeyCode.RightArrow)) stickX += 1f;
            if (Input.GetKey(KeyCode.UpArrow)) stickY += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) stickY -= 1f;
        }

        if (isLeftHanded)
        {
            stickX = -stickX;
        }

        float targetYaw = stickX * maxSwingAngle;
        Quaternion targetRot = startLocalRot * Quaternion.Euler(0f, targetYaw, 0f);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * smoothSpeed);

        float zOffset = stickY >= 0f ? stickY * maxReachForward : stickY * maxPullBack;
        float xOffset = stickX * maxSideShift;
        Vector3 targetPos = startLocalPos + new Vector3(xOffset, 0f, zOffset);
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * smoothSpeed);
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