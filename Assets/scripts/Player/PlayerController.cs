using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    public enum PlayerNum
    {
        Player1,
        Player2,
    }

    [Header("Player")]
    public PlayerNum playerNumber;

    [Header("References")]
    public Rigidbody rb;
    public Transform movementDirection;
    public Animator animator;

    [Header("Movement Keys")]
    public KeyCode up = KeyCode.UpArrow;
    public KeyCode down = KeyCode.DownArrow;
    public KeyCode left = KeyCode.LeftArrow;
    public KeyCode right = KeyCode.RightArrow;
    public KeyCode jump = KeyCode.Space;
    public KeyCode push = KeyCode.Return;
    public KeyCode exit = KeyCode.Escape;

    [Header("Movement")]
    public float moveForce = 30f;
    public float maxSpeed = 5f;
    public float airMoveForce = 8f;
    public float maxAirSpeed = 3f;

    public float turnStrength = 0.7f;
    public float turnDamping = 12f;

    public float jumpForce = 10f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Sound Effects")]
    public AudioClip JumpFX;
    public AudioClip PushFX;
    public AudioClip PopFX;
    public AudioClip WalkFX;

    [Header("Push")]
    [Header("Push Objects")]
    public LayerMask pushableLayers;   // Players plus anything else you want to push
    public float objectPushForce = 10f;
    public float objectPushUp = 1f;     
    public float pushRange = 1.5f;    // How close the other player must be
    public float pushForce = 15f;     // Sideways strength
    public float pushUpForce = 3f;    // Small upward kick so they slide less
    public float pushCooldown = 0.5f;

    float horizontalInput;
    float verticalInput;
    bool isGrounded;
    bool wantsToJump;
    bool wantsToPush;
    float nextPushTime;

    void Awake()
    {
        // Stops fast moving bodies from passing through walls
        SetupBody(rb);

        Rigidbody[] allBodies = GetComponentsInChildren<Rigidbody>();
        foreach (Rigidbody body in allBodies)
        {
            SetupBody(body);
        }
    }
    
    void SetupBody(Rigidbody body)
    {
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        // Limits how hard the physics pushes us out of things we overlap
        body.maxDepenetrationVelocity = 3f;
    }

    // Update is for reading input
    void Update()
    {
        
        horizontalInput = GetKeyAxis(right, left);
        verticalInput = GetKeyAxis(up, down);

        isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
        if (Input.GetKeyDown(exit))
        {
            SceneManager.LoadScene("Menu");
        }

        if (Input.GetKeyDown(jump) && isGrounded)
        {
            wantsToJump = true;
        }

        if (Input.GetKeyDown(push) && Time.time >= nextPushTime)
        {
            wantsToPush = true;
        }

        if (animator != null)
        {
            animator.SetBool("isGrounded", isGrounded);
            animator.SetBool("isRunning", horizontalInput != 0 || verticalInput != 0);
        }
    }
    float GetKeyAxis(KeyCode positive, KeyCode negative)
    {
        float value = 0f;
        if (Input.GetKey(positive)) value += 1f;
        if (Input.GetKey(negative)) value -= 1f;
        return value;
    }

    // FixedUpdate is for physics
    void FixedUpdate()
    {
        Vector3 moveDirection = GetMoveDirection();

        Move(moveDirection);
        Turn(moveDirection);

        if (wantsToJump)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);


            if (animator != null)
            {
                animator.SetTrigger("Jump");
            }

            SoundEffectManager.Instance.PlayFXClip(JumpFX, transform, 1f);

            wantsToJump = false;
        }

        if (wantsToPush)
        {
            Push();
            wantsToPush = false;
        }
    }

    Vector3 GetMoveDirection()
    {
        Vector3 forward = movementDirection.forward;
        Vector3 right = movementDirection.right;

        forward.y = 0;
        right.y = 0;

        Vector3 direction = forward.normalized * verticalInput + right.normalized * horizontalInput;

        if (direction.magnitude > 1f)
        {
            direction = direction.normalized;
        }

        return direction;
    }

    void Move(Vector3 moveDirection)
    {
        float force = moveForce;
        float speedLimit = maxSpeed;

        if (isGrounded == false)
        {
            force = airMoveForce;
            speedLimit = maxAirSpeed;
        }

        Vector3 flatVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);

        // Only push if we are under the speed limit
        if (flatVelocity.magnitude < speedLimit)
        {
            rb.AddForce(moveDirection * force);
        }
    }

    void Turn(Vector3 moveDirection)
    {
        float spin = rb.angularVelocity.y;

        // No input: just slow down any spinning
        if (moveDirection.magnitude < 0.1f)
        {
            rb.AddTorque(Vector3.up * -spin * turnDamping, ForceMode.Acceleration);
            return;
        }

        // How many degrees we need to turn to face the way we want to go
        float angle = Vector3.SignedAngle(rb.transform.forward, moveDirection, Vector3.up);

        // Turn towards it, and slow down the spin so we don't overshoot
        float torque = angle * turnStrength - spin * turnDamping;

        rb.AddTorque(Vector3.up * torque, ForceMode.Acceleration);
    }

    void Push()
    {

        nextPushTime = Time.time + pushCooldown;

        SoundEffectManager.Instance.PlayFXClip(PushFX, transform, 1f);

        if (animator != null)
        {
            animator.SetTrigger("Push");
        }

        Collider[] hits = Physics.OverlapSphere(
            rb.position,
            pushRange,
            pushableLayers,
            QueryTriggerInteraction.Ignore
        );

        // Bodies often have several colliders, so only push each one once
        HashSet<Rigidbody> alreadyPushed = new HashSet<Rigidbody>();

        foreach (Collider hit in hits)
        {
            Rigidbody body = hit.attachedRigidbody;

            if (body == null || body.isKinematic)
            {
                continue;
            }

            PlayerController otherPlayer = body.GetComponentInParent<PlayerController>();

            // Never push ourselves (this also covers our own limb bodies)
            if (otherPlayer == this)
            {
                continue;
            }

            // For a player, push their main body rather than whichever limb we hit
            Rigidbody target = otherPlayer != null ? otherPlayer.rb : body;

            if (alreadyPushed.Contains(target))
            {
                continue;
            }

            alreadyPushed.Add(target);

            // Flatten the direction so we push sideways, not into the ground
            Vector3 direction = target.worldCenterOfMass - rb.position;
            direction.y = 0f;
            direction.Normalize();

            if (otherPlayer != null)
            {
                Vector3 impulse = direction * pushForce + Vector3.up * pushUpForce;
                otherPlayer.rb.AddForce(impulse, ForceMode.Impulse);
                
            }
            else
            {
                Vector3 impulse = direction * objectPushForce + Vector3.up * objectPushUp;
                target.AddForce(impulse, ForceMode.Impulse);
            }
        }
    }



}
