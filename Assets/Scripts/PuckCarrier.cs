using UnityEngine;

public class PuckCarrier : MonoBehaviour
{
    [Header("References")]
    public Transform puckSocket;
    public Rigidbody puckRb;
    public Collider puckCollider;
    public player ownerPlayer;
    public VitaConePass passController;

    [Header("Stickhandling")]
    public float pickupRadius = 0.6f;
    public float followSpeed = 24f;
    public float releaseCooldown = 0.4f;

    public bool HasPuck { get; private set; }

    private float releaseTimer;
    private Collider[] ownerColliders;
    private bool ignoredPasserCollisions = false;

    void Awake()
    {
        if (ownerPlayer == null)
        {
            ownerPlayer = GetComponent<player>();
        }
        if (passController == null)
        {
            passController = GetComponent<VitaConePass>();
        }
        if (puckCollider == null && puckRb != null)
        {
            puckCollider = puckRb.GetComponent<Collider>();
        }
        ownerColliders = GetComponentsInChildren<Collider>();
    }

    void Update()
    {
        if (releaseTimer > 0f)
        {
            releaseTimer -= Time.deltaTime;
            if (releaseTimer <= 0f)
            {
                SetPasserCollisionIgnored(false);
            }
        }

        if (!HasPuck && releaseTimer <= 0f && puckSocket != null && puckRb != null)
        {
            if (passController != null && passController.AnyTeammateHasPuck(this))
            {
                return;
            }

            float dist = Vector3.Distance(puckSocket.position, puckRb.position);
            if (dist <= pickupRadius)
            {
                AttachPuck();
            }
        }
    }

    void FixedUpdate()
    {
        if (!HasPuck || puckSocket == null || puckRb == null) return;

        Vector3 targetPos = new Vector3(puckSocket.position.x, puckRb.position.y, puckSocket.position.z);
        Vector3 nextPos = Vector3.MoveTowards(puckRb.position, targetPos, followSpeed * Time.fixedDeltaTime);
        puckRb.MovePosition(nextPos);
        puckRb.velocity = Vector3.zero;
    }

    public void AttachPuck()
    {
        SetPasserCollisionIgnored(false);
        HasPuck = true;
        if (puckRb != null)
        {
            puckRb.velocity = Vector3.zero;
            puckRb.angularVelocity = Vector3.zero;
        }

        if (passController != null)
        {
            passController.OnPlayerAcquiredPuck(this);
        }
    }

    public void ReleasePuck(Vector3 launchDir, float impulse)
    {
        HasPuck = false;
        releaseTimer = releaseCooldown;

        if (puckRb != null)
        {
            Vector3 flatDir = new Vector3(launchDir.x, 0f, launchDir.z).normalized;
            // Nudge slightly in pass direction so a backpass doesn't start behind/inside the body
            Vector3 startPos = puckRb.position + flatDir * 0.45f;
            startPos.y = puckRb.position.y;
            puckRb.position = startPos;

            SetPasserCollisionIgnored(true);

            puckRb.velocity = Vector3.zero;
            puckRb.angularVelocity = Vector3.zero;
            puckRb.AddForce(launchDir * impulse, ForceMode.Impulse);
        }
    }

    private void SetPasserCollisionIgnored(bool ignore)
    {
        if (puckCollider == null || ownerColliders == null) return;
        if (ignoredPasserCollisions == ignore) return;

        for (int i = 0; i < ownerColliders.Length; i++)
        {
            Collider c = ownerColliders[i];
            if (c != null && c != puckCollider)
            {
                Physics.IgnoreCollision(puckCollider, c, ignore);
            }
        }
        ignoredPasserCollisions = ignore;
    }
    public void ForceClearPuck()
    {
        HasPuck = false;
        releaseTimer = 0f;
        SetPasserCollisionIgnored(false);
    }
}