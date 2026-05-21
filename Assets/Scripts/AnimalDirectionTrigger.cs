using UnityEngine;

public class AnimalDirectionTrigger : MonoBehaviour
{
    private enum Direction
    {
        A = 0,
        B = 1,
        C = 2,
        D = 3
    }

    [Header("References")]
    [SerializeField] private RealSenseZoneUdpReceiver realSenseReceiver;
    [SerializeField] private IpadAnimationSender animationSender;

    [Header("Initial State")]
    [SerializeField] private Direction currentDirection = Direction.A;

    [Header("Stability")]
    [SerializeField] private float zoneHoldSeconds = 1.0f;
    [SerializeField] private float centerHoldSeconds = 1.0f;
    [SerializeField] private float idleHoldSeconds = 0.15f;

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;

    private string candidateZone = "NONE";
    private string confirmedZone = "NONE";
    private float candidateTimer = 0f;
    private float idleTimer = 0f;

    private bool isIdle = false;

    private void Start()
    {
        Debug.Log("[AnimalDirectionTrigger] Start");

        if (realSenseReceiver == null)
        {
            Debug.LogError("[AnimalDirectionTrigger] realSenseReceiver is not assigned.");
        }

        if (animationSender == null)
        {
            Debug.LogError("[AnimalDirectionTrigger] animationSender is not assigned.");
        }

        SendIdle();
    }

    private void Update()
    {
        if (realSenseReceiver == null || animationSender == null)
        {
            return;
        }

        if (!realSenseReceiver.HasObject)
        {
            HandleNoObject();
            return;
        }

        string zone = realSenseReceiver.Zone;

        if (!IsValidZone(zone))
        {
            HandleNoObject();
            return;
        }

        idleTimer = 0f;

        if (candidateZone != zone)
        {
            candidateZone = zone;
            candidateTimer = 0f;

            if (logDebug)
            {
                Debug.Log($"[AnimalDirectionTrigger] Candidate zone changed: {zone}");
            }
        }

        candidateTimer += Time.deltaTime;

        float requiredHoldSeconds = zone == "CENTER" ? centerHoldSeconds : zoneHoldSeconds;

        if (logDebug)
        {
            Debug.Log(
                $"[AnimalDirectionTrigger] zone={zone}, timer={candidateTimer:F2}/{requiredHoldSeconds:F2}, current={currentDirection}"
            );
        }

        if (candidateTimer < requiredHoldSeconds)
        {
            return;
        }

        if (confirmedZone == zone)
        {
            return;
        }

        confirmedZone = zone;
        HandleConfirmedZone(zone);
    }

    private void HandleNoObject()
    {
        candidateZone = "NONE";
        candidateTimer = 0f;
        confirmedZone = "NONE";

        idleTimer += Time.deltaTime;

        if (!isIdle && idleTimer >= idleHoldSeconds)
        {
            SendIdle();
        }
    }

    private void HandleConfirmedZone(string zone)
    {
        if (logDebug)
        {
            Debug.Log($"[AnimalDirectionTrigger] Confirmed zone={zone}, currentDirection={currentDirection}");
        }

        if (zone == "CENTER")
        {
            SendPet();
            return;
        }

        Direction targetDirection = ZoneToDirection(zone);

        if (targetDirection == currentDirection)
        {
            SendIdle();
            return;
        }

        Direction fromDirection = currentDirection;
        Direction toDirection = targetDirection;

        currentDirection = toDirection;

        string animationName = $"turn_{fromDirection}_to_{toDirection}";
        SendAnimation(animationName);
    }

    private void SendPet()
    {
        string animationName = $"pet_{currentDirection}";
        SendAnimation(animationName);
    }

    private void SendIdle()
    {
        string animationName = $"idle_{currentDirection}";
        SendAnimation(animationName);
    }

    private void SendAnimation(string animationName)
    {
        isIdle = animationName.StartsWith("idle_");

        if (logDebug)
        {
            Debug.Log($"[AnimalDirectionTrigger] Send {animationName}");
        }

        animationSender.SendAnimation(animationName, "all");
    }

    private Direction ZoneToDirection(string zone)
    {
        switch (zone)
        {
            case "A":
                return Direction.A;
            case "B":
                return Direction.B;
            case "C":
                return Direction.C;
            case "D":
                return Direction.D;
            default:
                return currentDirection;
        }
    }

    private bool IsValidZone(string zone)
    {
        return zone == "A"
            || zone == "B"
            || zone == "C"
            || zone == "D"
            || zone == "CENTER";
    }
}