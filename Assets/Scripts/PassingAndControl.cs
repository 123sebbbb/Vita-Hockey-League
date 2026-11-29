using System.Collections.Generic;
using UnityEngine;

public class PassingAndControl : MonoBehaviour
{
    [Header("Control & Possession")]
    public bool isControlled = true;
    public bool hasPuck = false;
    public float selfPickupCooldown = 0.25f;

    [Header("Cone Pass Settings")]
    [Tooltip("Total cone width in degrees (e.g. 60 means +/- 30 degrees from aim).")]
    public float coneAngle = 60f;
    public float maxPassRange = 35f;
    public float passSpeed = 22f;
    public KeyCode vitaPassButton = KeyCode.JoystickButton0; // Cross (X) on Vita

    [Header("References")]
    public Transform puck;
    public Rigidbody puckRb;
    public Transform puckSocket; // Blade sweet spot, or fallback to transform
    public Camera mainCamera;
    public List<PassingAndControl> teammates = new List<PassingAndControl>();

    private float pickupTimer = 0f;

    void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
        if (puck != null && puckRb == null)
        {
            puckRb = puck.GetComponent<Rigidbody>();
        }
    }

    void Update()
    {
        if (pickupTimer > 0f)
        {
            pickupTimer -= Time.deltaTime;
        }

        // Only the currently controlled player can initiate a pass
        if (!isControlled) return;

        if (hasPuck)
        {
            HoldPuckOnStick();

            if (Input.GetKeyDown(vitaPassButton))
            {
                ExecutePass();
            }
        }
    }

    private Vector3 GetAimDirection()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 rawInput = new Vector3(h, 0f, v);

        if (rawInput.sqrMagnitude > 0.04f && mainCamera != null)
        {
            Vector3 camForward = mainCamera.transform.forward;
            Vector3 camRight = mainCamera.transform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            return (camRight * h + camForward * v).normalized;
        }

        // Fallback to current facing if stick isn't pushed
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
    }

    private PassingAndControl FindBestTeammateInCone(Vector3 aimDir)
    {
        PassingAndControl bestTarget = null;
        float bestAngle = coneAngle * 0.5f;

        for (int i = 0; i < teammates.Count; i++)
        {
            PassingAndControl mate = teammates[i];
            if (mate == null || mate == this) continue;

            Vector3 toMate = mate.transform.position - transform.position;
            toMate.y = 0f;
            float dist = toMate.magnitude;

            if (dist < 0.1f || dist > maxPassRange) continue;

            Vector3 dirToMate = toMate / dist;
            float angle = Vector3.Angle(aimDir, dirToMate);

            if (angle <= bestAngle)
            {
                bestAngle = angle;
                bestTarget = mate;
            }
        }

        return bestTarget;
    }

    private void ExecutePass()
    {
        Vector3 aimDir = GetAimDirection();
        PassingAndControl target = FindBestTeammateInCone(aimDir);

        Vector3 launchDir = aimDir;
        if (target != null)
        {
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                launchDir = toTarget.normalized;
            }
        }

        // 1. Release puck from this player
        hasPuck = false;
        pickupTimer = selfPickupCooldown;

        if (puck != null)
        {
            puck.SetParent(null);
            Vector3 spawnPos = puckSocket != null
                ? puckSocket.position
                : transform.position + launchDir * 1.0f;
            spawnPos.y = puck.position.y;
            puck.position = spawnPos;
        }

        if (puckRb != null)
        {
            puckRb.isKinematic = false;
            puckRb.velocity = launchDir * passSpeed;
        }

        // 2. Hand off control if there is a target teammate; otherwise keep control
        //    so you don't lose your active skater when passing into open ice.
        if (target != null)
        {
            TransferControlTo(target);
        }
    }

    public void TransferControlTo(PassingAndControl newControlledPlayer)
    {
        if (newControlledPlayer == null) return;

        // Clear control on this player and all teammates, then enable only on the new one
        isControlled = false;
        for (int i = 0; i < teammates.Count; i++)
        {
            if (teammates[i] != null)
            {
                teammates[i].isControlled = false;
            }
        }

        newControlledPlayer.isControlled = true;
    }

    public void ReceivePuck()
    {
        if (pickupTimer > 0f) return;

        hasPuck = true;
        TransferControlTo(this);

        if (puckRb != null)
        {
            puckRb.velocity = Vector3.zero;
            puckRb.angularVelocity = Vector3.zero;
            puckRb.isKinematic = true;
        }

        if (puck != null && puckSocket != null)
        {
            puck.SetParent(puckSocket);
            puck.localPosition = Vector3.zero;
        }
    }

    private void HoldPuckOnStick()
    {
        if (puck != null && puckSocket != null)
        {
            if (puck.parent != puckSocket)
            {
                puck.SetParent(puckSocket);
            }
            puck.localPosition = Vector3.zero;
        }
    }

    // Call this when the puck touches/enters this player's pickup trigger or collider
    private void OnTriggerEnter(Collider other)
    {
        if (puck != null && (other.transform == puck || other.transform.IsChildOf(puck)))
        {
            if (!hasPuck && pickupTimer <= 0f)
            {
                ReceivePuck();
            }
        }
    }
}