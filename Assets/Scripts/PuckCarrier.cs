using UnityEngine;

public class PuckCarrier : MonoBehaviour
{
    [Header("References")]
    public Transform puckSocket;
    public Rigidbody puckRb;

    [Header("Stickhandling")]
    public float pickupRadius = 0.6f;
    public float followSpeed = 24f;
    public float releaseCooldown = 0.25f;

    public bool HasPuck { get; private set; }

    private float releaseTimer;

    void Update()
    {
        if (releaseTimer > 0f)
        {
            releaseTimer -= Time.deltaTime;
        }

        if (!HasPuck && releaseTimer <= 0f && puckSocket != null && puckRb != null)
        {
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
        HasPuck = true;
        puckRb.velocity = Vector3.zero;
        puckRb.angularVelocity = Vector3.zero;
    }

    public void ReleasePuck(Vector3 impulse)
    {
        HasPuck = false;
        releaseTimer = releaseCooldown;
        puckRb.AddForce(impulse, ForceMode.Impulse);
    }
}