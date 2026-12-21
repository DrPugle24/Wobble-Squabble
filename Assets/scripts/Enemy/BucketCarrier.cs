using UnityEngine;
using System.Collections.Generic;

// Put this on the bucket object (it needs a kinematic Rigidbody).
// Add a Box Collider with "Is Trigger" ticked that covers the inside of the bucket.
// Anything with a Rigidbody inside that trigger gets carried along with the bucket.
[RequireComponent(typeof(Rigidbody))]
public class BucketCarrier : MonoBehaviour
{
    // How strongly things inside are pulled along. Higher = stuck to the bucket more.
    public float carryStrength = 4f;

    // An empty object placed at the surface of the bucket's inside floor
    public Transform bucketFloor;

    // Small upward push while touching the bucket (keep this lower than gravity)
    public float contactLift = 3f;

    // How hard to push things back up if they sink below the floor
    public float floorPushStrength = 60f;

    // Stops the push getting huge if something is very deep
    public float maxSinkDepth = 0.5f;

    Rigidbody rb;
    Vector3 lastPosition;
    Quaternion lastRotation;

    // Every rigidbody inside the bucket, and how many of its colliders are inside
    Dictionary<Rigidbody, int> bodiesInside = new Dictionary<Rigidbody, int>();

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        lastPosition = rb.position;
        lastRotation = rb.rotation;
    }

    void OnTriggerEnter(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;

        if (body == null || body.isKinematic)
        {
            return;
        }

        if (bodiesInside.ContainsKey(body))
        {
            bodiesInside[body]++;
        }
        else
        {
            bodiesInside.Add(body, 1);
        }
    }

    void OnTriggerExit(Collider other)
    {
        Rigidbody body = other.attachedRigidbody;

        if (body == null || bodiesInside.ContainsKey(body) == false)
        {
            return;
        }

        bodiesInside[body]--;

        if (bodiesInside[body] <= 0)
        {
            bodiesInside.Remove(body);
        }
    }

    // Runs every physics step while something is touching the bucket's solid colliders
    void OnCollisionStay(Collision collision)
    {
        Rigidbody body = collision.rigidbody;

        if (body == null || body.isKinematic)
        {
            return;
        }

        // A small push up, weaker than gravity so the player still rests on the floor
        body.AddForce(Vector3.up * contactLift, ForceMode.Acceleration);
    }

    // If something has sunk below the bucket floor, push it back up
    void PushUpFromBottom(Rigidbody body)
    {
        if (bucketFloor == null)
        {
            return;
        }

        // How far the body's centre is below the floor (positive = below)
        // We use the bucket's own up direction so it still works when tilted
        float depth = Vector3.Dot(bucketFloor.position - body.worldCenterOfMass, transform.up);

        if (depth <= 0f)
        {
            return;
        }

        depth = Mathf.Min(depth, maxSinkDepth);

        // Push up harder the deeper it is
        body.AddForce(transform.up * depth * floorPushStrength, ForceMode.Acceleration);

        // Slow down any downward movement so it doesn't keep sinking
        float downSpeed = Vector3.Dot(body.linearVelocity, transform.up);

        if (downSpeed < 0f)
        {
            body.AddForce(transform.up * -downSpeed * 5f, ForceMode.Acceleration);
        }
    }

    void FixedUpdate()
    {
        // Work out how fast the bucket is moving
        Vector3 velocity = (rb.position - lastPosition) / Time.fixedDeltaTime;

        // Work out how fast the bucket is rotating (so tilting carries things too)
        Quaternion rotationChange = rb.rotation * Quaternion.Inverse(lastRotation);
        rotationChange.ToAngleAxis(out float angle, out Vector3 axis);

        if (angle > 180f)
        {
            angle -= 360f;
        }

        Vector3 angularVelocity = axis * (angle * Mathf.Deg2Rad / Time.fixedDeltaTime);

        lastPosition = rb.position;
        lastRotation = rb.rotation;

        foreach (KeyValuePair<Rigidbody, int> pair in bodiesInside)
        {
            Rigidbody body = pair.Key;

            if (body == null)
            {
                continue;
            }

            // How fast the bucket is moving at the spot where this body is
            Vector3 offset = body.worldCenterOfMass - rb.position;
            Vector3 bucketVelocity = velocity + Vector3.Cross(angularVelocity, offset);

            // Sideways only, so jumping and falling still work normally
            bucketVelocity.y = 0f;

            Vector3 bodyVelocity = body.linearVelocity;
            bodyVelocity.y = 0f;

            // Pull the body towards the bucket's speed
            Vector3 difference = bucketVelocity - bodyVelocity;
            body.AddForce(difference * carryStrength, ForceMode.Acceleration);

            // Stop things sinking through the bottom
            PushUpFromBottom(body);

            // Tell the player how fast the bucket is moving, so walking still works
            PlayerController player = body.GetComponentInParent<PlayerController>();

           
        }
    }
}