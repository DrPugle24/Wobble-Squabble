using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class CraneController : MonoBehaviour
{
    public enum ControlMode
    {
        AI,       // Single player: the crane is controlled by the computer
        Player2   // Two player: the crane is controlled by a human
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
    public float turnSpeed = 360f;          // Degrees per second
    public bool rotateWhileMoving = false;  // Tick to let the crane turn as it moves
    public float patrolRange = 12f;
    public float patrolWaitTime = 2f;

    [Header("PLAYER 2 CONTROLS")]
    public float playerMoveSpeed = 5f;
    public KeyCode upKey = KeyCode.UpArrow;
    public KeyCode downKey = KeyCode.DownArrow;
    public KeyCode leftKey = KeyCode.LeftArrow;
    public KeyCode rightKey = KeyCode.RightArrow;
    public KeyCode scoopKey = KeyCode.Return;   // Scoop / release

    [Header("PLAYER 1 (the one being scooped)")]
    public Transform player;
    public float detectionRange = 15f;

    [Header("SCOOPING")]
    public float scoopStoppingDistance = 1.5f;  // How close the AI gets before scooping
    public float catchRange = 3f;               // Player must be this close to be caught
    public float scoopCooldown = 3f;            // AI waits this long before scooping again

    [Header("DEBUGGING")]
    public bool debugLogs = true;               // Prints each step to the Console

    [Header("DROP OFF (AI only)")]
    public Transform dropOffPoint;

    [Header("CRANE ARM JOINTS")]
    public Transform bone;
    public Transform bone001;
    public Transform bone002;
    public Transform bone003;   // The bucket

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
    private FixedJoint carryJoint;

    private bool isCarrying;
    private bool isBusy;            // True while a scoop / release sequence is running
    private float patrolTimer;
    private float nextScoopTime;    // Used for the AI cooldown

    public bool IsAnimating { get; private set; }

    // ==========================================
    // SETUP
    // ==========================================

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
            agent.stoppingDistance = scoopStoppingDistance;

        // Setup checks. These only print warnings, they don't change anything.
        if (bucketRigidbody != null && bucketRigidbody == playerCarryRigidbody)
            Debug.LogError("Crane: Bucket Rigidbody and Player Rigidbody are the SAME object! Assign them separately.");

        if (bucketRigidbody != null && !bucketRigidbody.isKinematic)
            Debug.LogWarning("Crane: The bucket Rigidbody is not kinematic. Tick 'Is Kinematic' on it in the Inspector.");
    }

    // Call this from your menu: crane.SetControlMode(CraneController.ControlMode.Player2);
    public void SetControlMode(ControlMode newMode)
    {
        controlMode = newMode;

        if (agent != null && agent.isOnNavMesh)
            agent.ResetPath();
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        // The NavMeshAgent only turns the crane in AI mode, and only if
        // rotateWhileMoving is ticked. Player 2 turns the crane manually.
        agent.updateRotation = (controlMode == ControlMode.AI && rotateWhileMoving);

        if (controlMode == ControlMode.AI)
            RunAI();
        else
            RunPlayer2();
    }

    // ==========================================
    // AI CONTROLLER (single player)
    // ==========================================

    void RunAI()
    {
        // Don't do anything else while scooping or carrying.
        if (isBusy)
            return;

        if (player == null)
        {
            Patrol();
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);
        bool cooldownFinished = Time.time >= nextScoopTime;

        if (distance <= detectionRange && cooldownFinished)
            ChasePlayer(distance);
        else
            Patrol();
    }

    void Patrol()
    {
        state = CraneState.Patrol;
        agent.isStopped = false;

        bool reachedDestination = !agent.pathPending &&
            (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance);

        if (reachedDestination)
        {
            patrolTimer += Time.deltaTime;

            if (patrolTimer >= patrolWaitTime)
            {
                Vector3 randomPoint = transform.position + Random.insideUnitSphere * patrolRange;

                NavMeshHit hit;

                if (NavMesh.SamplePosition(randomPoint, out hit, patrolRange, NavMesh.AllAreas))
                    agent.SetDestination(hit.position);

                patrolTimer = 0f;
            }
        }
    }

    void ChasePlayer(float distance)
    {
        state = CraneState.Chase;
        agent.isStopped = false;
        agent.SetDestination(player.position);

        // Scoop when we are close to the player in a straight line...
        bool closeEnough = distance <= scoopStoppingDistance + 0.5f;

        // ...or when the agent has arrived at the end of its path
        // (this covers the player standing slightly off the NavMesh).
        bool agentArrived = !agent.pathPending &&
                            agent.pathStatus != NavMeshPathStatus.PathInvalid &&
                            agent.remainingDistance <= scoopStoppingDistance + 0.1f;

        if (closeEnough || agentArrived)
        {
            Log("Chase finished. Starting scoop. Distance to player: " + distance.ToString("F2"));
            StartScoop();
        }
    }

    // ==========================================
    // PLAYER 2 CONTROLLER (two player)
    // ==========================================

    void RunPlayer2()
    {
        // Wait for any scoop / release animation to finish.
        if (isBusy)
            return;

        // While carrying, the crane stays still and Player 2 can drop the player.
        if (isCarrying)
        {
            state = CraneState.Carrying;
            agent.isStopped = true;

            if (Input.GetKeyDown(scoopKey))
                StartCoroutine(ReleaseSequence());

            return;
        }

        state = CraneState.Patrol;
        agent.isStopped = false;

        Vector3 movement = GetPlayer2Input();

        if (movement.sqrMagnitude > 0.01f)
        {
            agent.Move(movement * playerMoveSpeed * Time.deltaTime);

            // Turn smoothly towards the direction we are moving (only if enabled).
            if (rotateWhileMoving)
            {
                Quaternion targetRotation = Quaternion.LookRotation(movement);

                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    turnSpeed * Time.deltaTime
                );
            }
        }

        if (Input.GetKeyDown(scoopKey))
            StartScoop();
    }

    // Uses its own keys so it doesn't clash with Player 1's WASD controls.
    Vector3 GetPlayer2Input()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (Input.GetKey(rightKey)) horizontal += 1f;
        if (Input.GetKey(leftKey)) horizontal -= 1f;
        if (Input.GetKey(upKey)) vertical += 1f;
        if (Input.GetKey(downKey)) vertical -= 1f;

        return new Vector3(horizontal, 0f, vertical).normalized;
    }

    // ==========================================
    // SCOOP SEQUENCE
    // ==========================================

    public void StartScoop()
    {
        if (isBusy || isCarrying || player == null)
            return;

        StartCoroutine(ScoopSequence());
    }

    IEnumerator ScoopSequence()
    {
        isBusy = true;
        state = CraneState.Scooping;
        agent.isStopped = true;

        // The AI turns to face the player. Player 2 aims by themselves.
        if (controlMode == ControlMode.AI)
            

        Log("Approach pose");
        yield return PlayPoseAndWait(approachPose);

        Log("Lower pose");
        yield return PlayPoseAndWait(lowerPose);

        Log("Scoop pose");
        yield return PlayPoseAndWait(scoopPose);

        // Only catch the player if they are close enough.
        bool inRange = PlayerInRange();
        Log("Player in range: " + inRange);

        if (inRange)
            AttachPlayer();

        if (isCarrying)
        {
            Log("Lift pose (carrying player)");
            yield return PlayPoseAndWait(liftPose);

            if (controlMode == ControlMode.AI)
                yield return CarryToDropOff();
            else
                state = CraneState.Carrying;   // Player 2 chooses when to drop
        }
        else
        {
            // Missed! Go back to rest.
            Log("Missed. Returning to rest pose");
            yield return PlayPoseAndWait(restPose);
            state = CraneState.Patrol;
        }

        nextScoopTime = Time.time + scoopCooldown;
        agent.isStopped = false;
        isBusy = false;
        Log("Scoop sequence finished");
    }

 

    bool PlayerInRange()
    {
        // Measure from the bucket, because the bucket is what actually scoops.
        Transform from = (bucketRigidbody != null) ? bucketRigidbody.transform : transform;

        float distance = Vector3.Distance(from.position, player.position);

        Log("Bucket to player distance: " + distance.ToString("F2") +
            " (catchRange is " + catchRange + ")");

        return distance <= catchRange;
    }

    // Select the crane in the Scene view to see the catch range as a yellow sphere.
    void OnDrawGizmosSelected()
    {
        if (bucketRigidbody == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(bucketRigidbody.transform.position, catchRange);
    }

    // ==========================================
    // PLAYER CARRYING
    // ==========================================

    void AttachPlayer()
    {
        if (bucketRigidbody == null || playerCarryRigidbody == null)
        {
            Debug.LogWarning("Crane: Assign the bucket and player Rigidbody references!");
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

    // Only lets go of the player. The arm is reset by whoever calls this.
    void ReleasePlayer()
    {
        if (carryJoint != null)
        {
            Destroy(carryJoint);
            carryJoint = null;
        }

        isCarrying = false;
    }

    // Used by Player 2 to drop the player and reset the arm.
    IEnumerator ReleaseSequence()
    {
        isBusy = true;

        ReleasePlayer();

        yield return PlayPoseAndWait(restPose);

        state = CraneState.Patrol;
        isBusy = false;
    }

    // Used by the AI to take the player to the drop-off point.
    IEnumerator CarryToDropOff()
    {
        state = CraneState.Returning;

        if (dropOffPoint == null)
        {
            Debug.LogWarning("Crane: No drop-off point assigned! Dropping the player here.");
        }
        else
        {
            agent.isStopped = false;
            agent.SetDestination(dropOffPoint.position);

            float timeout = 20f;   // Safety: never get stuck forever

            yield return null;     // Give the agent a frame to start its path

            while ((agent.pathPending ||
                    agent.remainingDistance > agent.stoppingDistance + 0.2f) &&
                   timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            agent.isStopped = true;
        }

        ReleasePlayer();

        yield return new WaitForSeconds(1f);
        yield return PlayPoseAndWait(restPose);

        state = CraneState.Patrol;
    }

    // ==========================================
    // ARM ANIMATION SYSTEM
    // ==========================================

    public void Rest() { StartPose(restPose); }
    public void Approach() { StartPose(approachPose); }
    public void Lower() { StartPose(lowerPose); }
    public void Scoop() { StartPose(scoopPose); }
    public void Lift() { StartPose(liftPose); }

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

        // Safety: never wait longer than the pose should take (plus a little extra),
        // so a stuck animation can't freeze the whole sequence.
        float maxWait = (pose != null ? pose.duration : 0f) + 1f;

        while (IsAnimating && maxWait > 0f)
        {
            maxWait -= Time.deltaTime;
            yield return null;
        }
    }

    // Prints to the Console only when "Debug Logs" is ticked.
    void Log(string message)
    {
        if (debugLogs)
            Debug.Log("Crane: " + message);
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
            t = t * t * (3f - 2f * t);   // Smooth start and end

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