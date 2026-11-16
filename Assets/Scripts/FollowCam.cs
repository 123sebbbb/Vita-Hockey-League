using UnityEngine;

public class FollowCam : MonoBehaviour
{
    [Header("Target to Follow")]
    public Transform playerTarget;

    [Header("Broadcast Camera Settings")]
    public Vector3 offset = new Vector3(0f, 25f, -25f);
    public float followSpeed = 5f;

    // Fixed rotation angles (45 degrees tilt looking down the ice)


    private void LateUpdate()
    {
        if (playerTarget == null) return;

        // Calculate position relative to player
        Vector3 targetPosition = playerTarget.position + offset;

        // Smoothly interpolate position
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * followSpeed);

        // Force camera rotation to remain locked at broadcast angle
    }
}
