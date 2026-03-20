using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class Runner_Agent : Agent
{
    [SerializeField] private Transform _chaser;
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private LayerMask obstacleMask;

    private Rigidbody rb;
    private bool isGrounded = true;

    private float previousDistance;
    private Vector3 startPos;

    private Vector3[] rayDirections;
    private float maxRayDistance = 8f;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        transform.localPosition = startPos;

        rayDirections = new Vector3[]
        {
            Vector3.forward,
            (Vector3.forward + Vector3.up * 0.5f).normalized,
            (Vector3.forward + Vector3.right).normalized,
            (Vector3.forward - Vector3.right).normalized,
            Vector3.right,
            Vector3.left
        };
    }

    public override void OnEpisodeBegin()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        startPos = transform.localPosition;

        previousDistance = Vector3.Distance(transform.localPosition, _chaser.localPosition);
    }

    private bool CheckGrounded()
    {
        return Physics.CheckSphere(transform.position + Vector3.down * 0.1f, 0.25f, obstacleMask);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        Vector3 rel = (_chaser.localPosition - transform.localPosition) / 10f;
        sensor.AddObservation(rel);

        sensor.AddObservation(transform.localPosition / 10f);

        Vector3 origin = transform.position + Vector3.up * 0.2f;

        foreach (var dir in rayDirections)
        {
            if (Physics.Raycast(origin, transform.TransformDirection(dir), out RaycastHit hit, maxRayDistance, obstacleMask))
            {
                sensor.AddObservation(hit.distance / maxRayDistance);
                sensor.AddObservation(hit.collider.bounds.size.y / 5f);
            }
            else
            {
                sensor.AddObservation(1f);
                sensor.AddObservation(0f);
            }
        }

        sensor.AddObservation(isGrounded ? 1f : 0f);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        int move = actions.DiscreteActions[0];
        int jump = actions.DiscreteActions[1];

        isGrounded = CheckGrounded();

        MoveAgent(move);

        if (jump == 1 && isGrounded)
            TryJump();

        float currentDistance = Vector3.Distance(transform.localPosition, _chaser.localPosition);
        AddReward(currentDistance * 0.001f);

        AddReward(0.001f);

        AddReward(transform.localPosition.y * 0.002f);

        if (jump == 1 && !isGrounded)
            AddReward(0.01f);
    }

    private void MoveAgent(int action)
    {
        Vector3 dir = Vector3.zero;

        switch (action)
        {
            case 1: dir = Vector3.forward; break;
            case 2: dir = Vector3.back; break;
            case 3: dir = Vector3.right; break;
            case 4: dir = Vector3.left; break;
        }

        rb.linearVelocity = new Vector3(dir.x * moveSpeed, rb.linearVelocity.y, dir.z * moveSpeed);
    }

    private void TryJump()
    {
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Chaser"))
        {
            AddReward(-10f);
            EndEpisode();
        }
    }
}
