using System.Collections.Generic;
using UnityEngine;

public class VitaConePass : MonoBehaviour
{
    [Header("Touch / Tap Pass")]
    public bool enableTapToPass = true;
    public float tapPassRadius = 3.0f;

    [Header("Vita Pass Input")]
    public string passButtonName = "Cross";
    public KeyCode vitaPassButton = KeyCode.JoystickButton0; // Cross (X) on PS Vita
    public bool allowSpaceFallbackInEditor = true;

    [Header("Cancel Pass Input (L1)")]
    public string cancelButtonName = "Left Shoulder";
    public KeyCode vitaCancelButtonFallback = KeyCode.JoystickButton4; // L1 fallback
    public bool allowEditorCancelKey = true;
    public KeyCode editorCancelKey = KeyCode.Q;

    [Header("Aim Axes")]
    public string primaryHorizontalAxis = "Left Stick Horizontal";
    public string primaryVerticalAxis = "Left Stick Vertical";
    public string legacyHorizontalAxis = "Horizontal";
    public string legacyVerticalAxis = "Vertical";

    [Header("Cone Targeting")]
    [Tooltip("Total cone width in degrees (e.g. 90 = +/- 45 degrees from aim direction).")]
    [Range(10f, 180f)]
    public float coneAngle = 90f;
    public float maxPassRange = 40f;
    public float passImpulse = 18f;

    [Header("Vision Cone Visualization")]
    [Tooltip("Show vision cone in Game view / Vita build while holding X.")]
    public bool showRuntimeConeWhileHolding = true;
    [Tooltip("Optional LineRenderer for Game view / Vita runtime cone. Auto-created if null and showRuntimeConeWhileHolding is true.")]
    public LineRenderer runtimeConeLine;
    public float runtimeConeWidth = 0.06f;
    public bool showPassConeGizmo = true;
    public bool onlyShowGizmoWhenHoldingOrControlled = true;
    public Color coneColor = new Color(0f, 0.9f, 1f, 0.85f);
    public int coneSegments = 24;

    [Header("References")]
    public player selfPlayer;
    public PuckCarrier selfCarrier;
    public Camera mainCamera;
    public FollowCam followCam;
    [Tooltip("Add all controllable players on your team here (or leave empty to auto-find in scene).")]
    public List<VitaConePass> teamPassControllers = new List<VitaConePass>();

    private static readonly List<VitaConePass> allControllers = new List<VitaConePass>();
    private bool isHoldingPass = false;
    private bool passCancelledThisHold = false;

    void OnEnable()
    {
        if (!allControllers.Contains(this))
        {
            allControllers.Add(this);
        }
    }

    void OnDisable()
    {
        allControllers.Remove(this);
        SetRuntimeConeVisible(false);
    }

    void Awake()
    {
        if (selfPlayer == null)
        {
            selfPlayer = GetComponent<player>();
        }
        if (selfCarrier == null)
        {
            selfCarrier = GetComponent<PuckCarrier>();
        }
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
        if (followCam == null)
        {
            followCam = FindObjectOfType<FollowCam>();
        }

        EnsureRuntimeConeLine();
        SetRuntimeConeVisible(false);
    }

    void Start()
    {
        if (teamPassControllers.Count == 0)
        {
            for (int i = 0; i < allControllers.Count; i++)
            {
                if (allControllers[i] != null && !teamPassControllers.Contains(allControllers[i]))
                {
                    teamPassControllers.Add(allControllers[i]);
                }
            }
        }
        else if (!teamPassControllers.Contains(this))
        {
            teamPassControllers.Add(this);
        }

        if (selfPlayer != null && selfPlayer.isControlled && followCam != null)
        {
            followCam.playerTarget = selfPlayer.transform;
        }
    }

    void Update()
    {
        if (selfPlayer == null || selfCarrier == null)
        {
            ResetHoldState();
            return;
        }

        if (!selfPlayer.isControlled || !selfCarrier.HasPuck)
        {
            ResetHoldState();
            return;
        }

        bool holdDown = SafeGetButtonDown(passButtonName) ||
                        Input.GetKeyDown(vitaPassButton) ||
                        (allowSpaceFallbackInEditor && Input.GetKeyDown(KeyCode.Space));

        bool holdHeld = SafeGetButton(passButtonName) ||
                        Input.GetKey(vitaPassButton) ||
                        (allowSpaceFallbackInEditor && Input.GetKey(KeyCode.Space));

        bool holdReleased = SafeGetButtonUp(passButtonName) ||
                            Input.GetKeyUp(vitaPassButton) ||
                            (allowSpaceFallbackInEditor && Input.GetKeyUp(KeyCode.Space));

        bool pressedCancel = SafeGetButtonDown(cancelButtonName) ||
                             Input.GetKeyDown(vitaCancelButtonFallback) ||
                             (allowEditorCancelKey && Input.GetKeyDown(editorCancelKey));

        if (holdDown)
        {
            isHoldingPass = true;
            passCancelledThisHold = false;
        }

        if (isHoldingPass && pressedCancel)
        {
            passCancelledThisHold = true;
            isHoldingPass = false;
            SetRuntimeConeVisible(false);
            return;
        }

        if (isHoldingPass)
        {
            if (holdHeld && !holdReleased)
            {
                UpdateRuntimeCone();
                return;
            }

            // Released X without cancelling -> execute the pass
            bool shouldFire = !passCancelledThisHold;
            ResetHoldState();

            if (shouldFire)
            {
                ExecutePass();
            }
            return;
        }

        SetRuntimeConeVisible(false);
        HandleTapPass();
    }

    public void CancelPass()
    {
        if (isHoldingPass)
        {
            passCancelledThisHold = true;
        }
        isHoldingPass = false;
        SetRuntimeConeVisible(false);
    }

    private void ResetHoldState()
    {
        isHoldingPass = false;
        passCancelledThisHold = false;
        SetRuntimeConeVisible(false);
    }

    private void EnsureRuntimeConeLine()
    {
        if (!showRuntimeConeWhileHolding) return;

        if (runtimeConeLine == null)
        {
            GameObject coneObj = new GameObject("PassVisionCone");
            coneObj.transform.SetParent(transform);
            runtimeConeLine = coneObj.AddComponent<LineRenderer>();
        }

        runtimeConeLine.useWorldSpace = true;
        runtimeConeLine.loop = true;
        runtimeConeLine.startWidth = runtimeConeWidth;
        runtimeConeLine.endWidth = runtimeConeWidth;
        runtimeConeLine.startColor = coneColor;
        runtimeConeLine.endColor = coneColor;

        if (runtimeConeLine.sharedMaterial == null)
        {
            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null)
            {
                runtimeConeLine.sharedMaterial = new Material(unlitShader);
            }
        }
    }

    private void SetRuntimeConeVisible(bool visible)
    {
        if (runtimeConeLine != null && runtimeConeLine.gameObject.activeSelf != visible)
        {
            runtimeConeLine.gameObject.SetActive(visible);
        }
    }

    private void UpdateRuntimeCone()
    {
        if (!showRuntimeConeWhileHolding)
        {
            SetRuntimeConeVisible(false);
            return;
        }

        EnsureRuntimeConeLine();
        if (runtimeConeLine == null) return;

        SetRuntimeConeVisible(true);

        Vector3 origin = GetPassOrigin() + Vector3.up * 0.15f;
        Vector3 aimDir = GetAimDirection();
        aimDir.y = 0f;
        if (aimDir.sqrMagnitude < 0.001f) aimDir = Vector3.forward;
        aimDir.Normalize();

        float halfAngle = coneAngle * 0.5f;
        float radius = Mathf.Min(maxPassRange, 12f);
        int arcSteps = Mathf.Max(4, coneSegments);

        // Build closed cone loop: origin -> left arc -> origin
        int totalPoints = arcSteps + 2;
        runtimeConeLine.positionCount = totalPoints;
        runtimeConeLine.startWidth = runtimeConeWidth;
        runtimeConeLine.endWidth = runtimeConeWidth;
        runtimeConeLine.startColor = coneColor;
        runtimeConeLine.endColor = coneColor;

        runtimeConeLine.SetPosition(0, origin);
        for (int i = 0; i <= arcSteps; i++)
        {
            float t = (float)i / arcSteps;
            float angle = Mathf.Lerp(-halfAngle, halfAngle, t);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * aimDir;
            runtimeConeLine.SetPosition(i + 1, origin + dir * radius);
        }
    }

    private Vector3 GetPassOrigin()
    {
        if (selfCarrier != null && selfCarrier.puckSocket != null)
        {
            return selfCarrier.puckSocket.position;
        }
        return transform.position;
    }

    private Vector3 GetTeammateSocketPosition(VitaConePass mate)
    {
        if (mate != null && mate.selfCarrier != null && mate.selfCarrier.puckSocket != null)
        {
            return mate.selfCarrier.puckSocket.position;
        }
        return mate.transform.position;
    }

    private Vector3 GetAimDirection()
    {
        float h = SafeGetAxis(primaryHorizontalAxis);
        float v = SafeGetAxis(primaryVerticalAxis);

        if (Mathf.Abs(h) < 0.01f && Mathf.Abs(v) < 0.01f)
        {
            h = SafeGetAxis(legacyHorizontalAxis);
            v = SafeGetAxis(legacyVerticalAxis);
        }

        Vector3 stickDir = new Vector3(h, 0f, v);

        if (stickDir.sqrMagnitude > 0.04f)
        {
            if (mainCamera != null)
            {
                Vector3 camForward = mainCamera.transform.forward;
                Vector3 camRight = mainCamera.transform.right;
                camForward.y = 0f;
                camRight.y = 0f;
                camForward.Normalize();
                camRight.Normalize();

                return (camRight * h + camForward * v).normalized;
            }
            return stickDir.normalized;
        }

        if (selfPlayer != null)
        {
            Vector3 heading = selfPlayer.CurrentHeading;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.001f)
            {
                return heading.normalized;
            }
        }

        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
    }

    private VitaConePass FindClosestTeammateInCone(Vector3 aimDir, out Vector3 targetSocketPos)
    {
        VitaConePass closestMate = null;
        float closestDist = float.MaxValue;
        float halfCone = coneAngle * 0.5f;
        Vector3 origin = GetPassOrigin();

        targetSocketPos = Vector3.zero;

        for (int i = 0; i < teamPassControllers.Count; i++)
        {
            VitaConePass mate = teamPassControllers[i];
            if (mate == null || mate == this || mate.selfPlayer == null) continue;

            Vector3 socketPos = GetTeammateSocketPosition(mate);
            Vector3 toSocket = socketPos - origin;
            toSocket.y = 0f;
            float dist = toSocket.magnitude;

            if (dist < 0.1f || dist > maxPassRange) continue;

            Vector3 dirToSocket = toSocket / dist;
            float angle = Vector3.Angle(aimDir, dirToSocket);

            if (angle <= halfCone && dist < closestDist)
            {
                closestDist = dist;
                closestMate = mate;
                targetSocketPos = socketPos;
            }
        }

        return closestMate;
    }

    private void ExecutePass()
    {
        Vector3 aimDir = GetAimDirection();
        Vector3 origin = GetPassOrigin();
        Vector3 targetSocketPos;
        VitaConePass targetMate = FindClosestTeammateInCone(aimDir, out targetSocketPos);

        Vector3 launchDir = aimDir;
        if (targetMate != null)
        {
            Vector3 toTargetSocket = targetSocketPos - origin;
            toTargetSocket.y = 0f;
            if (toTargetSocket.sqrMagnitude > 0.001f)
            {
                launchDir = toTargetSocket.normalized;
            }
        }

        Debug.DrawRay(origin + Vector3.up * 0.25f, launchDir * 10f, Color.cyan, 1.5f);
        selfCarrier.ReleasePuck(launchDir, passImpulse);
    }

    private void HandleTapPass()
    {
        if (!enableTapToPass || mainCamera == null) return;

        bool hasPointerDown = false;
        Vector2 pointerPos = Vector2.zero;

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            hasPointerDown = true;
            pointerPos = Input.GetTouch(0).position;
        }
        else if (allowSpaceFallbackInEditor && Input.GetMouseButtonDown(0))
        {
            hasPointerDown = true;
            pointerPos = Input.mousePosition;
        }

        if (!hasPointerDown) return;

        float planeY = GetPassOrigin().y;
        Plane icePlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
        Ray ray = mainCamera.ScreenPointToRay(pointerPos);

        float enterDist;
        if (!icePlane.Raycast(ray, out enterDist)) return;

        Vector3 tapWorldPos = ray.GetPoint(enterDist);

        VitaConePass tappedMate = null;
        float bestDist = tapPassRadius;

        for (int i = 0; i < teamPassControllers.Count; i++)
        {
            VitaConePass mate = teamPassControllers[i];
            if (mate == null || mate == this || mate.selfPlayer == null) continue;

            Vector3 matePos = GetTeammateSocketPosition(mate);
            float d = Vector2.Distance(
                new Vector2(tapWorldPos.x, tapWorldPos.z),
                new Vector2(matePos.x, matePos.z)
            );

            if (d <= bestDist)
            {
                bestDist = d;
                tappedMate = mate;
            }
        }

        Vector3 origin = GetPassOrigin();
        Vector3 targetPoint = tappedMate != null ? GetTeammateSocketPosition(tappedMate) : tapWorldPos;
        Vector3 launchDir = targetPoint - origin;
        launchDir.y = 0f;

        if (launchDir.sqrMagnitude > 0.001f)
        {
            selfCarrier.ReleasePuck(launchDir.normalized, passImpulse);
        }
    }

    public bool AnyTeammateHasPuck(PuckCarrier requester)
    {
        for (int i = 0; i < teamPassControllers.Count; i++)
        {
            VitaConePass mate = teamPassControllers[i];
            if (mate != null && mate.selfCarrier != null && mate.selfCarrier != requester && mate.selfCarrier.HasPuck)
            {
                return true;
            }
        }
        return false;
    }

    public void OnPlayerAcquiredPuck(PuckCarrier receiverCarrier)
    {
        if (receiverCarrier == null || receiverCarrier.ownerPlayer == null) return;

        for (int i = 0; i < teamPassControllers.Count; i++)
        {
            VitaConePass mate = teamPassControllers[i];
            if (mate != null && mate.selfPlayer != null)
            {
                bool isReceiver = (mate.selfCarrier == receiverCarrier);
                mate.selfPlayer.isControlled = isReceiver;

                if (isReceiver && followCam != null)
                {
                    followCam.playerTarget = mate.selfPlayer.transform;
                }
            }
        }

        for (int i = 0; i < allControllers.Count; i++)
        {
            VitaConePass ctrl = allControllers[i];
            if (ctrl != null && ctrl.selfPlayer != null)
            {
                bool isReceiver = (ctrl.selfCarrier == receiverCarrier);
                ctrl.selfPlayer.isControlled = isReceiver;

                if (isReceiver && followCam != null)
                {
                    followCam.playerTarget = ctrl.selfPlayer.transform;
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        if (!showPassConeGizmo) return;
        if (onlyShowGizmoWhenHoldingOrControlled)
        {
            if (Application.isPlaying && !isHoldingPass) return;
            if (selfPlayer != null && !selfPlayer.isControlled) return;
        }

        Vector3 origin = GetPassOrigin() + Vector3.up * 0.15f;
        Vector3 aimDir = Application.isPlaying ? GetAimDirection() : transform.forward;
        aimDir.y = 0f;
        if (aimDir.sqrMagnitude < 0.001f) aimDir = Vector3.forward;
        aimDir.Normalize();

        float halfAngle = coneAngle * 0.5f;
        float radius = Mathf.Min(maxPassRange, 12f);

        Vector3 leftEdge = Quaternion.Euler(0f, -halfAngle, 0f) * aimDir;
        Vector3 rightEdge = Quaternion.Euler(0f, halfAngle, 0f) * aimDir;

        Gizmos.color = new Color(coneColor.r, coneColor.g, coneColor.b, 1f);
        Gizmos.DrawRay(origin, leftEdge * radius);
        Gizmos.DrawRay(origin, rightEdge * radius);
        Gizmos.DrawRay(origin, aimDir * radius);

        int segments = Mathf.Max(4, coneSegments);
        Vector3 prevPoint = origin + leftEdge * radius;
        for (int i = 1; i <= segments; i++)
        {
            float t = (float)i / segments;
            float currentAngle = Mathf.Lerp(-halfAngle, halfAngle, t);
            Vector3 dir = Quaternion.Euler(0f, currentAngle, 0f) * aimDir;
            Vector3 nextPoint = origin + dir * radius;
            Gizmos.DrawLine(prevPoint, nextPoint);
            prevPoint = nextPoint;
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

    private bool SafeGetButton(string buttonName)
    {
        if (string.IsNullOrEmpty(buttonName)) return false;
        try
        {
            return Input.GetButton(buttonName);
        }
        catch
        {
            return false;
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

    private bool SafeGetButtonUp(string buttonName)
    {
        if (string.IsNullOrEmpty(buttonName)) return false;
        try
        {
            return Input.GetButtonUp(buttonName);
        }
        catch
        {
            return false;
        }
    }
}