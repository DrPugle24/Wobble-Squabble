using UnityEngine;

public class ActiveRagdoll : MonoBehaviour
{
    [Header("References")]
    public Transform animatedRig;
    public Rigidbody rb;

    private ConfigurableJoint[] joints;
    private Transform[] animatedBones;

    private Quaternion[] initialRagdollRotations;
    private Quaternion[] initialAnimatedRotations;

    [Header("Rig Alignment")]
    public Vector3 positionOffset;
    public Vector3 rotationOffset;

    private void Start()
    {
        joints = GetComponentsInChildren<ConfigurableJoint>(true);

        animatedBones = new Transform[joints.Length];
        initialRagdollRotations = new Quaternion[joints.Length];
        initialAnimatedRotations = new Quaternion[joints.Length];

        int matched = 0;

        for (int i = 0; i < joints.Length; i++)
        {
            Transform ragdollBone = joints[i].transform;

            string path = GetBonePath(ragdollBone, transform);

            animatedBones[i] = animatedRig.Find(path);

            if (animatedBones[i] == null)
            {
                Debug.LogWarning("Missing animated bone: " + path);
                continue;
            }

            initialRagdollRotations[i] = ragdollBone.localRotation;
            initialAnimatedRotations[i] = animatedBones[i].localRotation;

            matched++;
        }

        Debug.Log("Active Ragdoll: Matched " + matched +
                  " out of " + joints.Length + " joints.");
    }

    private string GetBonePath(Transform bone, Transform root)
    {
        string path = bone.name;

        while (bone.parent != root)
        {
            bone = bone.parent;
            path = bone.name + "/" + path;
        }

        return path;
    }

    private void FixedUpdate()
    {
        for (int i = 0; i < joints.Length; i++)
        {
            if (animatedBones[i] == null)
                continue;

            Quaternion animationDelta =
            Quaternion.Inverse(initialAnimatedRotations[i]) *
            animatedBones[i].localRotation;

            Quaternion targetLocalRotation =
                initialRagdollRotations[i] * animationDelta;

            // Apply correction ONLY to the spine.


            joints[i].targetRotation = CalculateTargetRotation(
                targetLocalRotation,
                initialRagdollRotations[i],
                joints[i]
            );
        }
    }

    private void LateUpdate()
    {
        if (animatedRig == null) return;

        animatedRig.position = transform.position + positionOffset;

        animatedRig.rotation =
            transform.rotation * Quaternion.Euler(rotationOffset);
    }


    private Quaternion CalculateTargetRotation(
    Quaternion targetLocalRotation,
    Quaternion startLocalRotation,
    ConfigurableJoint joint)
    {
        Vector3 right = joint.axis;
        Vector3 forward = Vector3.Cross(joint.axis, joint.secondaryAxis).normalized;
        Vector3 up = Vector3.Cross(forward, right).normalized;
        Quaternion worldToJointSpace = Quaternion.LookRotation(forward, up);

        return Quaternion.Inverse(worldToJointSpace) *
               Quaternion.Inverse(targetLocalRotation) *
               startLocalRotation *
               worldToJointSpace;
    }
}