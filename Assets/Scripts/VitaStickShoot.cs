using UnityEngine;

public class VitaStickShoot : MonoBehaviour
{
    [Header("References")]
    public player selfPlayer;
    public PuckCarrier selfCarrier;
    public Transform skillStickTransform;
    public Camera mainCamera;

    [Header("Goal / Net Aiming")]
    public Transform goalCenter;
    public float goalWidth = 2.1f;
    public float goalHeight = 1.2f;
    public float shotImpulse = 24f;
    public float fallbackShotDistance = 14f;

    [Header("Right Stick Flick-Up Shot")]
    public string rightStickHorizontalAxis = "Right Stick Horizontal";
    public string rightStickVerticalAxis = "Right Stick Vertical";
    [Tooltip("Upward Y value required on the right stick to trigger a shot.")]
    [Range(0.3f, 0.95f)]
    public float flickUpThreshold = 0.75f;
    [Tooltip("Max time in seconds for an upward flick to register.")]
    public float maxFlickWindow = 0.22f;
    [Tooltip("If true, fires immediately on flick up; if false, fires when releasing after a flick up.")]
    public bool fireImmediatelyOnFlickUp = true;
    public float shotCooldown = 0.25f;

    [Header("Cancel & Subtle Forward Deke (L1)")]
    public string cancelButtonName = "Left Shoulder";
    public KeyCode vitaCancelButtonFallback = KeyCode.JoystickButton4; // L1 fallback
    public bool allowEditorCancelKey = true;
    public KeyCode editorCancelKey = KeyCode.Q;
    public float dekeForwardOffset = 0.14f;
    public float dekeSideShift = 0.08f;
    public float dekeAnimDuration = 0.16f;
    public float dekeCooldown = 0.25f;

    [Header("Left Stick Net Aim Axes")]
    public string leftStickHorizontalAxis = "Left Stick Horizontal";
    public string leftStickVerticalAxis = "Left Stick Vertical";
    public string fallbackHorizontalAxis = "Horizontal";
    public string fallbackVerticalAxis = "Vertical";

    [Header("Deke Visual Motion")]
    public float returnSmoothSpeed = 16f;

    [Header("PC Editor Testing Fallback")]
    public bool allowEditorKeys = true;
    public KeyCode editorFlickUpShootKey = KeyCode.E;

    private float flickTimer = 0f;
    private bool trackingFlickUp = false;
    private bool shotArmedByFlick = false;
    private float shotCooldownTimer = 0f;
    private float forwardDekeTimer = 0f;
    private float forwardDekeCooldownTimer = 0f;
    private float forwardDekeSideSign = 1f;
    private Vector3 stickBaseLocalPos;
    private Quaternion stickBaseLocalRot;
    private bool capturedStickBase = false;

    void Awake()
    {
        if (selfPlayer == null) selfPlayer = GetComponent<player>();
        if (selfCarrier == null) selfCarrier = GetComponent<PuckCarrier>();
        if (mainCamera == null) mainCamera = Camera.main;

        if (skillStickTransform == null)
        {
            SkillStickController stickCtrl = GetComponentInChildren<SkillStickController>();
            if (stickCtrl != null)
            {
                skillStickTransform = stickCtrl.transform;
            }
        }
    }

    void Start()
    {
        CaptureStickBase();
    }

    void Update()
    {
        CaptureStickBase();

        if (shotCooldownTimer > 0f) shotCooldownTimer -= Time.deltaTime;
        if (forwardDekeTimer > 0f) forwardDekeTimer -= Time.deltaTime;
        if (forwardDekeCooldownTimer > 0f) forwardDekeCooldownTimer -= Time.deltaTime;

        UpdateDekeVisual();

        if (selfPlayer == null || selfCarrier == null) return;
        if (!selfPlayer.isControlled || !selfCarrier.HasPuck)
        {
            ResetShotState();
            return;
        }

        bool pressedCancel = SafeGetButtonDown(cancelButtonName) ||
                             Input.GetKeyDown(vitaCancelButtonFallback) ||
                             (allowEditorCancelKey && Input.GetKeyDown(editorCancelKey));

        if (pressedCancel)
        {
            CancelShotAndDoSubtleDeke();
            return;
        }

        if (allowEditorKeys && Input.GetKeyDown(editorFlickUpShootKey) && shotCooldownTimer <= 0f)
        {
            FireShot();
            ResetShotState();
            return;
        }

        float rsY = SafeGetAxis(rightStickVerticalAxis);

        // Only upward movement past flickUpThreshold can trigger or arm a shot
        if (rsY >= flickUpThreshold && shotCooldownTimer <= 0f)
        {
            if (!trackingFlickUp)
            {
                trackingFlickUp = true;
                flickTimer = 0f;

                if (fireImmediatelyOnFlickUp)
                {
                    FireShot();
                    shotArmedByFlick = false;
                    trackingFlickUp = false;
                    return;
                }
                else
                {
                    shotArmedByFlick = true;
                }
            }
            else
            {
                flickTimer += Time.deltaTime;
                if (flickTimer > maxFlickWindow)
                {
                    // Held up past flick window: disarm if waiting for release
                    shotArmedByFlick = false;
                }
            }
        }
        else
        {
            if (!fireImmediatelyOnFlickUp && shotArmedByFlick && trackingFlickUp && flickTimer <= maxFlickWindow)
            {
                FireShot();
            }

            ResetShotState();
        }
    }

    public void CancelShotAndDoSubtleDeke()
    {
        ResetShotState();

        if (forwardDekeCooldownTimer <= 0f)
        {
            forwardDekeSideSign = -forwardDekeSideSign;
            forwardDekeTimer = dekeAnimDuration;
            forwardDekeCooldownTimer = dekeCooldown;
        }
    }

    private void CaptureStickBase()
    {
        if (!capturedStickBase && skillStickTransform != null)
        {
            stickBaseLocalPos = skillStickTransform.localPosition;
            stickBaseLocalRot = skillStickTransform.localRotation;
            capturedStickBase = true;
        }
    }

    private void ResetShotState()
    {
        flickTimer = 0f;
        trackingFlickUp = false;
        shotArmedByFlick = false;
    }

    private void UpdateDekeVisual()
    {
        if (skillStickTransform == null || !capturedStickBase) return;

        if (forwardDekeTimer > 0f)
        {
            Vector3 subtleDekePos = stickBaseLocalPos + new Vector3(
                forwardDekeSideSign * dekeSideShift,
                0f,
                dekeForwardOffset
            );
            Quaternion subtleDekeRot = stickBaseLocalRot * Quaternion.Euler(0f, forwardDekeSideSign * 12f, 0f);

            skillStickTransform.localPosition = Vector3.Lerp(
                skillStickTransform.localPosition,
                subtleDekePos,
                Time.deltaTime * returnSmoothSpeed
            );
            skillStickTransform.localRotation = Quaternion.Slerp(
                skillStickTransform.localRotation,
                subtleDekeRot,
                Time.deltaTime * returnSmoothSpeed
            );
        }
    }

    private Vector2 GetLeftStickAim()
    {
        float lx = SafeGetAxis(leftStickHorizontalAxis);
        float ly = SafeGetAxis(leftStickVerticalAxis);

        if (Mathf.Abs(lx) < 0.01f && Mathf.Abs(ly) < 0.01f)
        {
            lx = SafeGetAxis(fallbackHorizontalAxis);
            ly = SafeGetAxis(fallbackVerticalAxis);
        }

        return new Vector2(Mathf.Clamp(lx, -1f, 1f), Mathf.Clamp(ly, -1f, 1f));
    }

    private void FireShot()
    {
        shotCooldownTimer = shotCooldown;

        Vector2 netAim = GetLeftStickAim();
        Vector3 origin = (selfCarrier.puckSocket != null)
            ? selfCarrier.puckSocket.position
            : transform.position;

        Vector3 targetPoint;
        if (goalCenter != null)
        {
            float heightNormalized = Mathf.Clamp01((netAim.y + 1f) * 0.5f);
            targetPoint = goalCenter.position
                        + goalCenter.right * (netAim.x * (goalWidth * 0.5f))
                        + Vector3.up * (heightNormalized * goalHeight);
        }
        else
        {
            Vector3 fwd = (selfPlayer != null) ? selfPlayer.CurrentHeading : transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward;
            fwd.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float heightNormalized = Mathf.Clamp01((netAim.y + 1f) * 0.5f);

            targetPoint = origin
                        + fwd * fallbackShotDistance
                        + right * (netAim.x * (goalWidth * 0.5f))
                        + Vector3.up * (heightNormalized * goalHeight);
        }

        Vector3 shotDir = targetPoint - origin;
        if (shotDir.sqrMagnitude > 0.001f)
        {
            shotDir.Normalize();
            Debug.DrawRay(origin + Vector3.up * 0.25f, shotDir * 12f, Color.yellow, 1.5f);
            selfCarrier.ReleasePuck(shotDir, shotImpulse);
        }
    }

    private float SafeGetAxis(string axisName)
    {
        if (string.IsNullOrEmpty(axisName)) return 0f;
        try
        {
            return Input.GetAxis(axisName);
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
}