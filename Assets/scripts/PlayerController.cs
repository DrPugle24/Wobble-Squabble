using UnityEngine;

public class PlayerController : MonoBehaviour
{

    [Header("References")]
    public Rigidbody rb;
    public Transform movementDirection;

    [Header("Movement")]
    public float moveForce = 30f;
    public float maxSpeed = 5f;

    [Header("Rotation")]
    public float rotationSpeed = 10f;

    [Header("Jump")]
    public float jumpForce = 10f;
    public float jumpDelay = 0.1f;

    [Header("Air Movement")]
    public float airMoveForce = 8f;
    public float maxAirSpeed = 3f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    private float horizontalInput;
    private float verticalInput;
    private bool isGrounded;

    [Header("Animation")]
    public Animator animator;


    // Update is called once per frame
    private void Update()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");

        // Check whether the player is grounded
        isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        // Update animations
        if (animator != null)
        {
            animator.SetBool("isGrounded", isGrounded);

            bool isRunning =
                Mathf.Abs(horizontalInput) > 0.1f ||
                Mathf.Abs(verticalInput) > 0.1f;

            animator.SetBool("isRunning", isRunning);
        }

        // Jump input
        if (Input.GetButtonDown("Jump"))
        {
            Debug.Log("SPACE PRESSED! Grounded: " + isGrounded);

            if (isGrounded)
            {
                Jump();
            }
        }
    }

    private void FixedUpdate()
    {
        MovePlayer();
        RotatePlayer();

        Debug.DrawRay(transform.position, transform.forward * 2f, Color.blue);
        Debug.DrawRay(transform.position, rb.transform.forward * 2f, Color.red);
    }

    private void RotatePlayer()
    {
        Vector3 forward = movementDirection.forward;
        Vector3 right = movementDirection.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 movement =
            forward * verticalInput +
            right * horizontalInput;

        if (movement.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(movement);

        rb.MoveRotation(
            Quaternion.Slerp(
                rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            )
        );
    }

    private void MovePlayer()
    {
        Vector3 forward = movementDirection.forward;
        Vector3 right = movementDirection.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 movement =
            (forward * verticalInput) +
            (right * horizontalInput);

        if (movement.sqrMagnitude > 1f)
            movement.Normalize();

        // Different movement strength in air and on ground
        float currentForce = isGrounded ? moveForce : airMoveForce;
        float currentMaxSpeed = isGrounded ? maxSpeed : maxAirSpeed;

        rb.AddForce(movement * currentForce, ForceMode.Force);

        // Limit horizontal velocity
        Vector3 horizontalVelocity = new Vector3(
            rb.linearVelocity.x,
            0f,
            rb.linearVelocity.z
        );

        if (horizontalVelocity.magnitude > currentMaxSpeed)
        {
            horizontalVelocity =
                horizontalVelocity.normalized * currentMaxSpeed;

            rb.linearVelocity = new Vector3(
                horizontalVelocity.x,
                rb.linearVelocity.y,
                horizontalVelocity.z
            );
        }
    }

    private void Jump()
    {
        StartCoroutine(JumpAfterDelay());
    }

    private System.Collections.IEnumerator JumpAfterDelay()
    {
        yield return new WaitForSeconds(jumpDelay);

        rb.AddForce(
            Vector3.up * jumpForce,
            ForceMode.Impulse
        );

        if (animator != null)
        {
            animator.SetTrigger("Jump");
        }

        isGrounded = false;
    }

}





    /*  
     *  private void MovePlayer()
    {{
           Vector3 forward = rb.transform.forward;  // W/S movement

           Vector3 force = forward * horizontalInput * moveForce;

           rb.AddForce(force, ForceMode.Force);

           Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);  // limit Horizontal Speed

           if (horizontalVelocity.magnitude > maxSpeed)
           {
               horizontalVelocity = horizontalVelocity.normalized * maxSpeed;

               rb.linearVelocity = new Vector3(horizontalVelocity.x, rb.linearVelocity.y, horizontalVelocity.z);
           }
       }*/

    /*private void RotatePlayer()
    {
        if (Mathf.Abs(horizontalInput) < 0.01f)
        {
            return;
        }

        float rotationAmount = horizontalInput * rotationSpeed * Time.fixedDeltaTime;

        transform.Rotate(Vector3.up, rotationAmount, Space.World);
        
    }*/

