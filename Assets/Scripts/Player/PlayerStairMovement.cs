using UnityEngine;
using System.Collections;
using System;

public class PlayerStairMovement : MonoBehaviour
{
    private StairController stairController;

    private enum LaneJumpDirection
    {
        Left,
        Right
    }

    [Header("Lane Change Settings")]
    [SerializeField] private float laneChangeSpeed = 15f;
    [SerializeField] private float laneJumpDuration = 0.5f;
    private bool isLaneJumping;
    private float targetX;

    [Header("Climb Cycle Settings")]
    [SerializeField] private float climbCycleDuration = 1.333f;
    [SerializeField] private float climbDistancePerCycle = 0.812f;
    [SerializeField] private float climbAnimationSpeed = 1f;
    private bool isClimbingCycle;

    [Header("Ladder Exit Settings")]
    [SerializeField] private float ladderOutMoveSpeed = 0.6f;
    [SerializeField] private float ladderOutForwardSpeed = 0.4f;
    private bool isMovingDuringLadderOut;

    private Vector3 initialStairsPosition;

    // Δημόσιες ιδιότητες για πρόσβαση από άλλες κλάσεις
    public float ClimbAnimationSpeed => climbAnimationSpeed;
    public bool HasActiveStairController => stairController != null;

    public event Action ClimbCycleStarted;
    public event Action ClimbCycleCompleted;

    private bool IsAtTargetLane => Mathf.Approximately(transform.position.x, targetX);

    
    private void Update()
    {
        if (!isMovingDuringLadderOut) return;
        MoveDuringLadderOut();
    }

    public void SetStairController(StairController activeStairController)
    {
        stairController = activeStairController;
    }

    public void EnterStairMode(float startingTargetX)
    {
        StopMovement();
        targetX = startingTargetX;
        initialStairsPosition = transform.position;
    }

    public bool TryStartClimbCycle()
    {
        if (stairController == null) return false;

        if (isClimbingCycle || isLaneJumping) return false;

        if (stairController.IsPlayerBlocked(transform.position.y)) return false;

        StartCoroutine(ClimbCycleCoroutine());
        return true;
    }

    private bool TryMoveToLane(LaneJumpDirection direction)
    {
        if (stairController == null) return false;
        if (isLaneJumping || !IsAtTargetLane) return false;

        float previousTargetX = targetX;

        float newTargetX = direction == LaneJumpDirection.Left ? stairController.MoveToLeftLane() : stairController.MoveToRightLane();

        if (Mathf.Approximately(previousTargetX, newTargetX)) return false;
        targetX = newTargetX;
        StartLaneJump();

        return true;
    }

    public bool TryMoveToLeftLane()
    {
        return TryMoveToLane(LaneJumpDirection.Left);
    }

    public bool TryMoveToRightLane()
    {
        return TryMoveToLane(LaneJumpDirection.Right);
    }

    private void StartLaneJump()
    {
        if (isLaneJumping) return;
        StartCoroutine(LaneJumpCoroutine());
    }

    public void StopMovement()
    {
        StopAllCoroutines();
        isClimbingCycle = false;
        isLaneJumping = false;
        isMovingDuringLadderOut = false;
    }

    public void MoveToTargetLane()
    {
        Vector3 targetPosition = new Vector3(targetX, transform.position.y, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, laneChangeSpeed * Time.deltaTime);
    }

    private void MoveDuringLadderOut()
    {
        Vector3 movement = Vector3.up * ladderOutMoveSpeed + Vector3.forward * ladderOutForwardSpeed;
        transform.position += movement * Time.deltaTime;
    }

    public void StartLadderOutMovement()
    {
        isMovingDuringLadderOut = true;
    }

    public void StopLadderOutMovement()
    {
        isMovingDuringLadderOut = false;
    }

    public void ResetToInitialStairsPosition()
    {
        StopMovement();
 
        CharacterController characterController = GetComponent<CharacterController>();

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        transform.position = initialStairsPosition;
        targetX = initialStairsPosition.x;

        if (characterController != null)
        {
            characterController.enabled = true;
        }
    }

    public void CompleteStair()
    {
        if (stairController == null)
        {
            Debug.LogError("StairController is null");
            return;
        }

        stairController.CompleteStair();
    }

    public bool TryMoveToSafeLaneNearby()
    {
        if (stairController == null) return false;
        if (isLaneJumping || !IsAtTargetLane) return false;

        if (!stairController.TryToMovePlayerToSafeLane(transform.position.y, out float safeTargetX)) return false;
        targetX = safeTargetX;
        StartLaneJump(); 
        return true;
    }

    private IEnumerator ClimbCycleCoroutine()
    {
        isClimbingCycle = true;
        ClimbCycleStarted?.Invoke();

        float startY = transform.position.y;
        float targetY = startY + climbDistancePerCycle;

        float elapsedTime = 0f;

        float adjustedDuration = climbCycleDuration / climbAnimationSpeed;

        while (elapsedTime < adjustedDuration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / adjustedDuration);

            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(startY, targetY, t);
            transform.position = pos;
            yield return null;
        }

        Vector3 finalPos = transform.position;
        finalPos.y = targetY;
        transform.position = finalPos;

        isClimbingCycle = false;
        ClimbCycleCompleted?.Invoke();
    }

    private IEnumerator LaneJumpCoroutine()
    {
        isLaneJumping = true;
        yield return new WaitForSeconds(laneJumpDuration);
        isLaneJumping = false;
    }

    
}
