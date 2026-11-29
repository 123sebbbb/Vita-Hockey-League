using UnityEngine;

public class FollowCam : MonoBehaviour
{
    [Header("Targets")]
    public Transform playerTarget;
    public Transform puckTarget;

    [Header("Camera Mode Toggle (Vita Select)")]
    public bool followPuck = false;
    public string selectButtonName = "Select";
    public KeyCode vitaSelectButtonFallback = KeyCode.JoystickButton6;
    public bool allowEditorToggleKey = true;
    public KeyCode editorToggleKey = KeyCode.C;

    [Header("Follow Settings")]
    public Vector3 offset = new Vector3(0f, 12f, -10f);
    public float smoothSpeed = 8f;

    void Awake()
    {
        if (puckTarget == null)
        {
            GameObject puckObj = GameObject.Find("ice hockey puck");
            if (puckObj != null)
            {
                puckTarget = puckObj.transform;
            }
        }
    }

    void Update()
    {
        bool pressedToggle = SafeGetButtonDown(selectButtonName) ||
                             Input.GetKeyDown(vitaSelectButtonFallback) ||
                             (allowEditorToggleKey && Input.GetKeyDown(editorToggleKey));

        if (pressedToggle)
        {
            followPuck = !followPuck;
        }
    }

    void LateUpdate()
    {
        Transform activeTarget = followPuck && puckTarget != null ? puckTarget : playerTarget;
        if (activeTarget == null) return;

        Vector3 desiredPos = activeTarget.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);
        transform.LookAt(activeTarget.position);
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