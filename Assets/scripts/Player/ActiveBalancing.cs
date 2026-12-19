
using UnityEngine;

public class RagdollBalance : MonoBehaviour
{
    [Header("References")]
    public Rigidbody hips;

    [Header("Balance")]
    public float balanceStrength = 150f;
    public float balanceDamping = 20f;

    

    private void FixedUpdate()
    {
        BalancePlayer();
    }

    private void BalancePlayer()
    {
        if (hips == null) return;

        Vector3 currentUp = hips.transform.up;
        Vector3 targetUp = Vector3.up;

        Vector3 torqueAxis = Vector3.Cross(currentUp, targetUp);

        Vector3 torque =
            torqueAxis * balanceStrength -
            hips.angularVelocity * balanceDamping;

        hips.AddTorque(torque, ForceMode.Force);
    }
}
