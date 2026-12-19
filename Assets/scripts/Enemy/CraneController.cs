
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class CraneController : MonoBehaviour
{
    public enum ControlMode
    {
        AI,
        Player2
    }

    private enum CraneState
    {
        Patrol,
        Chase,
        Scooping,
        Carrying,
        Returning
    }

    [Header("CONTROL MODE")]
    public ControlMode controlMode = ControlMode.AI;

    [Header("CRANE MOVEMENT")]
    public NavMeshAgent agent;
    public float playerMoveSpeed = 5f;
    public float patrolRange = 12f;
    public float patrolWaitTime = 2f;

    [Header("PLAYER DETECTION")]
    public Transform player;
    public float detectionRange = 15f;
    public LayerMask playerLayer;

    [Header("SCOOP POSITION")]
    public Vector3 scoopOffset = new Vector3(0f, 0f, 2f);
    public float scoopStoppingDistance = 1.5f;
    public KeyCode scoopKey = KeyCode.E;

    [Header("DROP OFF")]
    public Transform dropOffPoint;

    [Header("CRANE ARM JOINTS")]
    public Transform bone;
    public Transform bone001;
    public Transform bone002;
    public Transform bone003;

    [Header("PLAYER CARRY PHYSICS")]
    public Rigidbody bucketRigidbody;
    public Rigidbody playerCarryRigidbody;

    [Header("ARM POSES")]
    public ArmPose restPose = new ArmPose();
    public ArmPose approachPose = new ArmPose();
    public ArmPose lowerPose = new ArmPose();
    public ArmPose scoopPose = new ArmPose();
    public ArmPose liftPose = new ArmPose();

    [System.Serializable]
    public class ArmPose
    {
        public Vector3 bone;
        public Vector3 bone001;
        public Vector3 bone002;
        public Vector3 bone003;

        public float duration = 2f;
    }

    // Original joint rotations
    private Quaternion originalBone;
    private Quaternion originalBone001;
    private Quaternion originalBone002;
    private Quaternion originalBone003;

    private CraneState state = CraneState.Patrol;

    private Coroutine armCoroutine;
    private Coroutine mainCoroutine;

    private FixedJoint carryJoint;

    private bool isCarrying;
    private float patrolTimer;

    public bool IsAnimating { get; private set; }

    void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (player == null)
        {
            GameObject foundPlayer = GameObject.Find("Chibiplayer");

            if (foundPlayer != null)
                player = foundPlayer.transform;
        }

        // Save the original arm rotations.
        if (bone != null)
            originalBone = bone.localRotation;

        if (bone001 != null)
            originalBone001 = bone001.localRotation;

        if (bone002 != null)
            originalBone002 = bone002.localRotation;

        if (bone003 != null)
            originalBone003 = bone003.localRotation;

        if (agent != null)
        {
            agent.stoppingDistance = scoopStoppingDistance;
        }
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        if (controlMode == ControlMode.AI)
        {
            RunAI();
        }
        else
        {
            RunPlayer2();
        }
    }

    // ==========================================
    // AI CONTROLLER
    // ==========================================

    void RunAI()
    {
        if (state == CraneState.Scooping ||
            state == CraneState.Carrying ||
            state == CraneState.Returning)
            return;

        if (player == null)
        {
            Patrol();
            return;
        }

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= detectionRange)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }
    }

    void Patrol()
    {
        state = CraneState.Patrol;

        if (agent.isStopped)
            agent.isStopped = false;

        if (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance)
        {
            patrolTimer += Time.deltaTime;

            if (patrolTimer >= patrolWaitTime)
            {
                Vector3 randomDirection =
                    Random.insideUnitSphere * patrolRange;

                randomDirection += transform.position;

                NavMeshHit hit;

                if (NavMesh.SamplePosition(
                    randomDirection,
                    out hit,
                    patrolRange,
                    NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                }

                patrolTimer = 0f;
            }
        }
    }


    void ChasePlayer()
    {
        state = CraneState.Chase;

        agent.isStopped = false;

        // Use the player's actual position as the target.
        // This prevents the target moving around as the crane rotates.
        Vector3 targetPosition = player.position;

        agent.SetDestination(targetPosition);

        if (!agent.pathPending &&
            agent.remainingDistance <= scoopStoppingDistance)
        {
            StartScoop();
        }
    }


    // ==========================================
    // PLAYER 2 CONTROLLER
    // ==========================================

    void RunPlayer2()
    {
        state = isCarrying ? CraneState.Carrying : CraneState.Patrol;

        if (IsAnimating)
            return;

        if (isCarrying)
        {
            agent.isStopped = true;

            if (Input.GetKeyDown(scoopKey))
                ReleasePlayer();

            return;
        }

        agent.isStopped = false;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 movement = new Vector3(
            horizontal,
            0f,
            vertical
        ).normalized;

        agent.Move(movement * playerMoveSpeed * Time.deltaTime);

        if (movement.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(movement);
        }

        if (Input.GetKeyDown(scoopKey))
        {
            StartScoop();
        }
    }

    // ==========================================
    // SCOOP SEQUENCE
    // ==========================================

    public void StartScoop()
    {
        if (state == CraneState.Scooping || isCarrying)
            return;

        if (player == null)
            return;

        if (mainCoroutine != null)
            StopCoroutine(mainCoroutine);

        mainCoroutine = StartCoroutine(ScoopSequence());
    }

    IEnumerator ScoopSequence()
    {
        state = CraneState.Scooping;

        agent.isStopped = true;

        yield return PlayPoseAndWait(approachPose);
        yield return PlayPoseAndWait(lowerPose);
        yield return PlayPoseAndWait(scoopPose);
        

        AttachPlayer();

        yield return PlayPoseAndWait(liftPose);

        if (controlMode == ControlMode.AI)
        {
            yield return CarryToDropOff();
        }
        else
        {
            state = CraneState.Carrying;
        }

        mainCoroutine = null;
    }

    // ==========================================
    // PLAYER CARRYING
    // ==========================================

    void AttachPlayer()
    {
        if (bucketRigidbody == null || playerCarryRigidbody == null)
        {
            Debug.LogWarning(
                "Crane: Assign the bucket and player Rigidbody references!"
            );
            return;
        }

        if (carryJoint != null)
            Destroy(carryJoint);

        carryJoint = bucketRigidbody.gameObject.AddComponent<FixedJoint>();

        carryJoint.connectedBody = playerCarryRigidbody;
        carryJoint.enableCollision = false;
        carryJoint.breakForce = Mathf.Infinity;
        carryJoint.breakTorque = Mathf.Infinity;

        isCarrying = true;
    }

    void ReleasePlayer()
    {
        if (carryJoint != null)
        {
            Destroy(carryJoint);
            carryJoint = null;
        }

        isCarrying = false;

        StartCoroutine(ResetArm());
    }

    IEnumerator ResetArm()
    {
        yield return PlayPoseAndWait(restPose);

        state = CraneState.Patrol;

        if (agent != null)
            agent.isStopped = false;
    }

    IEnumerator CarryToDropOff()
    {
        if (dropOffPoint == null)
        {
            Debug.LogWarning("Crane: No drop-off point assigned!");
            state = CraneState.Carrying;
            yield break;
        }

        state = CraneState.Returning;

        agent.isStopped = false;
        agent.SetDestination(dropOffPoint.position);

        while (agent.pathPending ||
               agent.remainingDistance > agent.stoppingDistance + 0.2f)
        {
            yield return null;
        }

        agent.isStopped = true;

        // Release the player at the destination.
        ReleasePlayer();

        yield return new WaitForSeconds(1f);

        yield return PlayPoseAndWait(restPose);

        agent.isStopped = false;
        state = CraneState.Patrol;
    }

    // ==========================================
    // ARM ANIMATION SYSTEM
    // ==========================================

    public void Rest()
    {
        StartPose(restPose);
    }

    public void Approach()
    {
        StartPose(approachPose);
    }

    public void Lower()
    {
        StartPose(lowerPose);
    }

    public void Scoop()
    {
        StartPose(scoopPose);
    }

    public void Lift()
    {
        StartPose(liftPose);
    }

    // Starts an animation without waiting for it.
    void StartPose(ArmPose pose)
    {
        if (pose == null)
            return;

        if (armCoroutine != null)
            StopCoroutine(armCoroutine);

        armCoroutine = StartCoroutine(AnimateArm(pose));
    }

    // Starts an animation and waits until it finishes.
    IEnumerator PlayPoseAndWait(ArmPose pose)
    {
        StartPose(pose);

        while (IsAnimating)
            yield return null;
    }

    IEnumerator AnimateArm(ArmPose pose)
    {
        IsAnimating = true;

        Quaternion startBone = bone != null
            ? bone.localRotation : Quaternion.identity;

        Quaternion startBone001 = bone001 != null
            ? bone001.localRotation : Quaternion.identity;

        Quaternion startBone002 = bone002 != null
            ? bone002.localRotation : Quaternion.identity;

        Quaternion startBone003 = bone003 != null
            ? bone003.localRotation : Quaternion.identity;

        Quaternion targetBone = originalBone * Quaternion.Euler(pose.bone);
        Quaternion targetBone001 = originalBone001 * Quaternion.Euler(pose.bone001);
        Quaternion targetBone002 = originalBone002 * Quaternion.Euler(pose.bone002);
        Quaternion targetBone003 = originalBone003 * Quaternion.Euler(pose.bone003);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, pose.duration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            if (bone != null)
                bone.localRotation = Quaternion.Slerp(startBone, targetBone, t);

            if (bone001 != null)
                bone001.localRotation = Quaternion.Slerp(startBone001, targetBone001, t);

            if (bone002 != null)
                bone002.localRotation = Quaternion.Slerp(startBone002, targetBone002, t);

            if (bone003 != null)
                bone003.localRotation = Quaternion.Slerp(startBone003, targetBone003, t);

            yield return null;
        }

        if (bone != null)
            bone.localRotation = targetBone;

        if (bone001 != null)
            bone001.localRotation = targetBone001;

        if (bone002 != null)
            bone002.localRotation = targetBone002;

        if (bone003 != null)
            bone003.localRotation = targetBone003;

        IsAnimating = false;
        armCoroutine = null;
    }
}

