using System.Collections;
using UnityEngine;

public sealed class AnimalDirectionUnityController : MonoBehaviour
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
    [SerializeField] private Transform animalRoot;
    [SerializeField] private Animator animalAnimator;

    [Header("Initial State")]
    [SerializeField] private Direction currentDirection = Direction.A;

    [Header("Direction Yaw Settings")]
    [SerializeField] private float yawA = 0f;
    [SerializeField] private float yawB = -90f;
    [SerializeField] private float yawC = 180f;
    [SerializeField] private float yawD = 90f;

    [Header("Stability")]
    [SerializeField] private float zoneHoldSeconds = 1.0f;
    [SerializeField] private float centerHoldSeconds = 1.0f;
    [SerializeField] private float idleHoldSeconds = 0.15f;

    [Header("Turn Motion")]
    [SerializeField] private float turnSpeedDegreesPerSecond = 120f;
    [SerializeField] private float turnFinishAngle = 1.0f;
    [SerializeField] private float minWalkSeconds = 0.6f;

    [Header("Pet Motion")]
    [SerializeField] private float petSeconds = 1.5f;

    [Header("Animator State Names")]
    [SerializeField] private string idleStateName = "idle";
    [SerializeField] private string walkStateName = "walk";
    [SerializeField] private string petStateName = "pet";
    [SerializeField] private int animatorLayer = 0;

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;

    private string candidateZone = "NONE";
    private string confirmedZone = "NONE";
    private float candidateTimer;
    private float idleTimer;

    private bool isIdle;
    private bool isBusy;

    private Coroutine activeRoutine;

    private void Start()
    {
        if (realSenseReceiver == null)
        {
            Debug.LogError("[AnimalDirectionUnityController] realSenseReceiver is not assigned.");
            enabled = false;
            return;
        }

        if (animalRoot == null)
        {
            Debug.LogError("[AnimalDirectionUnityController] animalRoot is not assigned.");
            enabled = false;
            return;
        }

        if (animalAnimator == null)
        {
            Debug.LogError("[AnimalDirectionUnityController] animalAnimator is not assigned.");
            enabled = false;
            return;
        }

        animalRoot.localRotation = Quaternion.Euler(0f, GetYaw(currentDirection), 0f);

        candidateZone = "NONE";
        confirmedZone = "NONE";
        candidateTimer = 0f;
        idleTimer = 0f;
        isBusy = false;

        PlayIdle();
    }

    private void Update()
    {
        if (realSenseReceiver == null)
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

        if (zone == "NONE")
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
                Debug.Log($"[AnimalDirectionUnityController] Candidate zone changed: {zone}");
            }
        }

        candidateTimer += Time.deltaTime;

        float requiredHoldSeconds = zone == "CENTER"
            ? centerHoldSeconds
            : zoneHoldSeconds;

        if (logDebug)
        {
            Debug.Log($"[AnimalDirectionUnityController] input zone={zone}, timer={candidateTimer:F2}/{requiredHoldSeconds:F2}, busy={isBusy}, current={currentDirection}");
        }

        if (candidateTimer < requiredHoldSeconds)
        {
            return;
        }

        if (isBusy)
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

        if (!isIdle && !isBusy && idleTimer >= idleHoldSeconds)
        {
            PlayIdle();
        }
    }

    private void HandleConfirmedZone(string zone)
    {
        if (logDebug)
        {
            Debug.Log($"[AnimalDirectionUnityController] Confirmed zone={zone}, currentDirection={currentDirection}");
        }

        if (zone == "CENTER")
        {
            StartPet();
            return;
        }

        Direction targetDirection = ZoneToDirection(zone);

        if (targetDirection == currentDirection)
        {
            PlayIdle();
            return;
        }

        StartTurn(targetDirection);
    }

    private void StartTurn(Direction targetDirection)
    {
        StopActiveRoutineIfNeeded();
        activeRoutine = StartCoroutine(TurnRoutine(targetDirection));
    }

    private IEnumerator TurnRoutine(Direction targetDirection)
    {
        isBusy = true;
        isIdle = false;

        PlayState(walkStateName);

        Quaternion targetRotation = Quaternion.Euler(0f, GetYaw(targetDirection), 0f);

        float elapsed = 0f;

        while (true)
        {
            elapsed += Time.deltaTime;

            animalRoot.localRotation = Quaternion.RotateTowards(
                animalRoot.localRotation,
                targetRotation,
                turnSpeedDegreesPerSecond * Time.deltaTime
            );

            float angle = Quaternion.Angle(animalRoot.localRotation, targetRotation);

            bool rotationFinished = angle <= turnFinishAngle;
            bool walkShownEnough = elapsed >= minWalkSeconds;

            if (rotationFinished && walkShownEnough)
            {
                break;
            }

            yield return null;
        }

        animalRoot.localRotation = targetRotation;
        currentDirection = targetDirection;

        isBusy = false;
        activeRoutine = null;

        PlayIdle();
    }

    private void StartPet()
    {
        StopActiveRoutineIfNeeded();
        activeRoutine = StartCoroutine(PetRoutine());
    }

    private IEnumerator PetRoutine()
    {
        isBusy = true;
        isIdle = false;

        PlayState(petStateName);

        yield return new WaitForSeconds(petSeconds);

        isBusy = false;
        activeRoutine = null;

        PlayIdle();
    }

    private void PlayIdle()
    {
        PlayState(idleStateName);
        isIdle = true;
    }

    private void PlayState(string stateName)
    {
        int stateHash = Animator.StringToHash(stateName);

        if (!animalAnimator.HasState(animatorLayer, stateHash))
        {
            Debug.LogWarning($"[AnimalDirectionUnityController] Animator state not found: {stateName}");
            return;
        }

        if (logDebug)
        {
            Debug.Log($"[AnimalDirectionUnityController] Play {stateName}");
        }

        animalAnimator.Play(stateHash, animatorLayer, 0f);
    }

    private void StopActiveRoutineIfNeeded()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        isBusy = false;
    }

    private float GetYaw(Direction direction)
    {
        switch (direction)
        {
            case Direction.A:
                return yawA;
            case Direction.B:
                return yawB;
            case Direction.C:
                return yawC;
            case Direction.D:
                return yawD;
            default:
                return yawA;
        }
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

    private static bool IsValidZone(string zone)
    {
        return zone == "A"
            || zone == "B"
            || zone == "C"
            || zone == "D"
            || zone == "CENTER";
    }
}