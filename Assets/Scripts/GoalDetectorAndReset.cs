using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GoalDetectorAndReset : MonoBehaviour
{
    [Header("Goal & Puck References")]
    [Tooltip("Tag on your puck GameObject (e.g. 'Puck'). Leave blank if assigning puckRb/puckCollider directly.")]
    public string puckTag = "Puck";
    public Rigidbody puckRb;
    public Collider puckCollider;

    [Header("Restart / Faceoff Settings")]
    [Tooltip("Where the puck resets (e.g., center ice or faceoff dot).")]
    public Transform puckSpawnPoint;
    [Tooltip("If true, waits for the reset key after a short celebration delay. If false, resets automatically after resetDelay.")]
    public bool requireKeyPressToReset = true;
    [Tooltip("Short delay in seconds right after a goal before showing the prompt / allowing reset.")]
    public float postGoalDelay = 0.5f;
    [Tooltip("Used only when requireKeyPressToReset is false.")]
    public float autoResetDelay = 1.5f;
    [Tooltip("Optional: stop puck motion immediately when goal is detected.")]
    public bool freezePuckDuringGoal = true;

    [Header("Reset Prompt Textbox")]
    [Tooltip("Optional UI Text component. If left empty, a simple OnGUI textbox will be drawn automatically.")]
    public Text promptUIText;
    public string promptMessage = "Press X to reset the puck";
    public KeyCode resetKey = KeyCode.X;
    public bool showOnGUIFallback = true;

    [Header("Optional Control & Carrier Reset")]
    public PuckCarrier[] allCarriers;
    [Tooltip("Optional player who gets isControlled = true on restart. Leave null to keep current control.")]
    public player startingControlledPlayer;
    public player[] allPlayers;

    private bool isGoalActive = false;
    private bool waitingForResetInput = false;

    void Awake()
    {
        if (puckRb == null)
        {
            GameObject puckObj = !string.IsNullOrEmpty(puckTag) ? GameObject.FindGameObjectWithTag(puckTag) : null;
            if (puckObj != null)
            {
                puckRb = puckObj.GetComponent<Rigidbody>();
                if (puckCollider == null)
                {
                    puckCollider = puckObj.GetComponent<Collider>();
                }
            }
        }
        else if (puckCollider == null)
        {
            puckCollider = puckRb.GetComponent<Collider>();
        }

        SetPromptVisible(false);
    }

    void Update()
    {
        if (!waitingForResetInput) return;

        if (Input.GetKeyDown(resetKey))
        {
            CompleteReset();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isGoalActive) return;

        bool matchesPuck = (puckCollider != null && other == puckCollider)
                        || (puckRb != null && other.attachedRigidbody == puckRb)
                        || (!string.IsNullOrEmpty(puckTag) && other.CompareTag(puckTag));

        if (!matchesPuck) return;

        StartCoroutine(HandleGoalRoutine());
    }

    private IEnumerator HandleGoalRoutine()
    {
        isGoalActive = true;
        waitingForResetInput = false;
        SetPromptVisible(false);

        // Detach puck from any carrier so FixedUpdate doesn't pull it back
        if (allCarriers != null)
        {
            for (int i = 0; i < allCarriers.Length; i++)
            {
                if (allCarriers[i] != null)
                {
                    allCarriers[i].ForceClearPuck();
                }
            }
        }

        if (freezePuckDuringGoal && puckRb != null)
        {
            puckRb.velocity = Vector3.zero;
            puckRb.angularVelocity = Vector3.zero;
        }

        // Hook in goal horn / scoreboard / celebration here if you want
        Debug.Log("GOAL!");

        if (requireKeyPressToReset)
        {
            if (postGoalDelay > 0f)
            {
                yield return new WaitForSeconds(postGoalDelay);
            }

            SetPromptVisible(true);
            waitingForResetInput = true;
        }
        else
        {
            if (autoResetDelay > 0f)
            {
                yield return new WaitForSeconds(autoResetDelay);
            }

            CompleteReset();
        }
    }

    public void CompleteReset()
    {
        waitingForResetInput = false;
        SetPromptVisible(false);

        ResetPuckToSpawn();
        ResetControlIfAssigned();

        isGoalActive = false;
    }

    public void ResetPuckToSpawn()
    {
        if (puckRb == null || puckSpawnPoint == null) return;

        puckRb.velocity = Vector3.zero;
        puckRb.angularVelocity = Vector3.zero;
        puckRb.position = puckSpawnPoint.position;
        puckRb.rotation = puckSpawnPoint.rotation;
    }

    private void ResetControlIfAssigned()
    {
        if (startingControlledPlayer == null || allPlayers == null) return;

        for (int i = 0; i < allPlayers.Length; i++)
        {
            if (allPlayers[i] != null)
            {
                allPlayers[i].isControlled = (allPlayers[i] == startingControlledPlayer);
            }
        }
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptUIText != null)
        {
            promptUIText.gameObject.SetActive(visible);
            if (visible)
            {
                promptUIText.text = promptMessage;
            }
        }
    }

    void OnGUI()
    {
        if (!showOnGUIFallback || !waitingForResetInput || promptUIText != null) return;

        float boxWidth = 320f;
        float boxHeight = 50f;
        float x = (Screen.width - boxWidth) * 0.5f;
        float y = (Screen.height - boxHeight) * 0.5f;

        GUI.Box(new Rect(x, y, boxWidth, boxHeight), promptMessage);
    }
}