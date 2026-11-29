using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class player : MonoBehaviour
{
    [Header("Control State")]
    public bool isControlled = true;

    [Header("Input Axes & Buttons")]
    public string moveHorizontalAxis = "Left Stick Horizontal";
    public string moveVerticalAxis = "Left Stick Vertical";
    public string fallbackHorizontalAxis = "Horizontal";
    public string fallbackVerticalAxis = "Vertical";
    public string shootButtonName = "Circle";

    [Header("Speed Settings")]
    [Tooltip("Maximum top speed achievable.")]
    public float maxSpeed = 15f;
    [Tooltip("Current speed value (read-only/tweakable for debug).")]
    public float speed = 0f;
    [Tooltip("Initial speed burst given as soon as you push the stick from a standstill.")]
    public float initialBurst = 3f;
    [Tooltip("Speed threshold under which the player instantly snaps heading without a turning radius.")]
    public float instantSnapSpeedThreshold = 2f;

    [Header("Acceleration Settings")]
    [Tooltip("Base acceleration multiplier.")]
    public float accel = 1f;
    [Tooltip("Global acceleration scaling factor applied every frame.")]
    public float accelRateMultiplier = 10f;
    [Tooltip("Speed threshold below which the initial burst is triggered.")]
    public float burstSpeedThreshold = 1f;

    [Header("Turning Rates & Rotation")]
    [Tooltip("Base turn speed multiplier (1.0 = 360 deg/sec).")]
    public float turnSpeed = 0.2f;
    [Tooltip("Speed multiplier for visual mesh rotation smoothing.")]
    public float visualRotationSpeed = 20f;

    [Header("Sharp Turn Settings")]
    [Tooltip("Angle threshold (in degrees) where a turn transitions from normal to sharp.")]
    public float sharpTurnAngleThreshold = 35f;
    [Tooltip("Turn speed multiplier applied during sharp turns (e.g. 1.3 = 30% faster pivot).")]
    public float sharpTurnSpeedMultiplier = 1.3f;
    [Tooltip("Decay factor for scrubbing speed while making a sharp turn.")]
    public float turnDecay = 5f;
    [Tooltip("Multiplier scaling the turnDecay speed loss.")]
    public float sharpTurnDecayMultiplier = 1.5f;

    [Header("180 Reversal Settings")]
    [Tooltip("Angle threshold (in degrees) to trigger a 180 hard stop reversal.")]
    public float reversalAngleThreshold = 120f;
    [Tooltip("Locked speed value maintained before and after the reversal reset delay.")]
    public float reversalMinSpeed = 3f;
    [Tooltip("Delay (in seconds) before snapping to the new heading during a 180 reversal.")]
    public float reversalResetDelay = 0.15f;

    [Header("Gliding & Friction")]
    [Tooltip("Decay rate at which speed drains when letting go of the stick completely.")]
    public float glideDecay = 1.5f;

    [Header("UI & Debug")]
    [SerializeField]
    private TextMeshProUGUI speedTextUI;

    public Vector3 CurrentHeading
    {
        get { return currentHeading; }
    }

    // Internal state variables
    private Rigidbody rb;
    private Vector3 currentHeading = Vector3.forward;
    private Camera mainCamera;
    private Coroutine resetHeadingCoroutine;
    private bool isReversing = false;
    private int lastSpeedKMH = -1;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX |
                         RigidbodyConstraints.FreezeRotationY |
                         RigidbodyConstraints.FreezeRotationZ;

        mainCamera = Camera.main;
    }

    void Start()
    {
        SetSpeedText("0 KM/H");
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
    }

    public void SetSpeedText(string newSpeed)
    {
        if (speedTextUI != null)
        {
            speedTextUI.text = newSpeed;
        }
    }

    void Update()
    {
        float x = isControlled ? GetMoveAxis(moveHorizontalAxis, fallbackHorizontalAxis) : 0f;
        float z = isControlled ? GetMoveAxis(moveVerticalAxis, fallbackVerticalAxis) : 0f;

        Vector3 rawInput = new Vector3(x, 0f, z);

        if (isControlled && rawInput.sqrMagnitude > 0.01f)
        {
            Vector3 inputDir;
            if (mainCamera != null)
            {
                Vector3 camForward = mainCamera.transform.forward;
                camForward.y = 0f;
                camForward.Normalize();

                Vector3 camRight = Vector3.Cross(Vector3.up, camForward).normalized;
                inputDir = (camForward * z + camRight * x).normalized;
            }
            else
            {
                inputDir = rawInput.normalized;
            }

            float angleDifference = Vector3.Angle(currentHeading, inputDir);

            // 1) 180 REVERSAL TRIGGER
            if (!isReversing && angleDifference > reversalAngleThreshold && speed > reversalMinSpeed)
            {
                speed = reversalMinSpeed;
                isReversing = true;

                if (resetHeadingCoroutine != null)
                {
                    StopCoroutine(resetHeadingCoroutine);
                }
                resetHeadingCoroutine = StartCoroutine(ResetHeadingAfterDelay(inputDir, reversalResetDelay));
            }
            // 0) INSTANT SNAP FROM STANDSTILL
            else if (!isReversing && speed < instantSnapSpeedThreshold)
            {
                currentHeading = inputDir;
            }
            // 2) SHARP TURN
            else if (!isReversing && angleDifference > sharpTurnAngleThreshold)
            {
                float turnDegreesPerSecond = turnSpeed * 360f * sharpTurnSpeedMultiplier;
                currentHeading = Vector3.RotateTowards(currentHeading, inputDir, turnDegreesPerSecond * Mathf.Deg2Rad * Time.deltaTime, 0f).normalized;

                speed -= turnDecay * Time.deltaTime * sharpTurnDecayMultiplier;
                speed = Mathf.Max(speed, 0f);
            }
            // 3) NORMAL TURN
            else if (!isReversing)
            {
                float turnDegreesPerSecond = turnSpeed * 360f;
                currentHeading = Vector3.RotateTowards(currentHeading, inputDir, turnDegreesPerSecond * Mathf.Deg2Rad * Time.deltaTime, 0f).normalized;
            }

            // ACCELERATION PHASE
            if (!isReversing && angleDifference <= reversalAngleThreshold)
            {
                if (speed < burstSpeedThreshold)
                {
                    speed = initialBurst;
                }
                else if (speed < maxSpeed)
                {
                    float speedRatio = speed / maxSpeed;
                    float dynamicAccel = accel * (1f - speedRatio);

                    speed += dynamicAccel * Time.deltaTime * accelRateMultiplier;
                    speed = Mathf.Min(speed, maxSpeed);
                }
            }
        }
        else
        {
            // Stop reversal coroutine if control was handed away mid-reversal
            if (!isControlled && isReversing)
            {
                isReversing = false;
                if (resetHeadingCoroutine != null)
                {
                    StopCoroutine(resetHeadingCoroutine);
                    resetHeadingCoroutine = null;
                }
            }

            // Gliding phase: Coast along current heading when no input is provided or not controlled
            if (speed > 0f)
            {
                speed -= glideDecay * Time.deltaTime;
                speed = Mathf.Max(speed, 0f);
            }
        }

        // Apply movement velocity
        Vector3 moveVelocity = currentHeading * speed;
        moveVelocity.y = rb.velocity.y;
        rb.velocity = moveVelocity;

        // Smoothly rotate visual model to match heading
        if (currentHeading.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(currentHeading, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * visualRotationSpeed);
        }

        // Only update the speed UI for the currently controlled player
        if (isControlled)
        {
            Vector3 horizontalVelocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
            int currentSpeedKMH = Mathf.RoundToInt(horizontalVelocity.magnitude);
            if (currentSpeedKMH != lastSpeedKMH)
            {
                SetSpeedText(string.Format("{0} KM/H", currentSpeedKMH));
                lastSpeedKMH = currentSpeedKMH;
            }
        }
    }

    public bool PressedShootButton()
    {
        return isControlled && SafeGetButtonDown(shootButtonName);
    }

    private float GetMoveAxis(string primaryName, string fallbackName)
    {
        float val = SafeGetAxisRaw(primaryName);
        if (Mathf.Abs(val) < 0.01f && !string.IsNullOrEmpty(fallbackName))
        {
            val = SafeGetAxisRaw(fallbackName);
        }
        return val;
    }

    private float SafeGetAxisRaw(string axisName)
    {
        if (string.IsNullOrEmpty(axisName)) return 0f;
        try
        {
            return Input.GetAxisRaw(axisName);
        }
        catch
        {
            return 0f;
        }
    }

    private bool SafeGetButtonDown(string buttonName)
    {
        if (string.IsNullOrEmpty(buttonName)) return false;
        try
        {
            return Input.GetButtonDown(buttonName);
        }
        catch
        {
            return false;
        }
    }

    private IEnumerator ResetHeadingAfterDelay(Vector3 dir, float delay)
    {
        yield return new WaitForSeconds(delay);

        currentHeading = dir;
        speed = reversalMinSpeed;

        isReversing = false;
        resetHeadingCoroutine = null;
    }
}