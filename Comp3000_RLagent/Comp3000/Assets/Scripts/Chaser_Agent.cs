using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class Chaser_Agent : Agent
{
    
    public Transform target;

    [Header("Movement")]
    public float moveSpeed = 4f;
    public float jumpForce = 6f;

    [Header("Environment")]
    public LayerMask obstacleMask;

    private Rigidbody rb;
    private Vector3 startPos;
    private Quaternion startRot;
    public int CurrentEpisode { get; private set; }


    private Vector3[] rayDirs;
    private float maxRayDist = 8f;

    private float prevDistance;
    private bool grounded;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        startPos = transform.localPosition;
        startRot = transform.localRotation;

        rayDirs = new Vector3[]
        {
            Vector3.forward,
            Vector3.back,
            Vector3.right,
            Vector3.left,
            (Vector3.forward + Vector3.right).normalized,
            (Vector3.forward - Vector3.right).normalized
        };
    }

    public override void OnEpisodeBegin()
{
    CurrentEpisode++;

    rb.linearVelocity = Vector3.zero;
    rb.angularVelocity = Vector3.zero;

    transform.localPosition = startPos;
    transform.localRotation = startRot;

    if (target != null)
        prevDistance = Vector3.Distance(transform.localPosition, target.localPosition);
}


    public override void CollectObservations(VectorSensor sensor)
    {
        // Relative target position
        if (target != null)
            sensor.AddObservation((target.localPosition - transform.localPosition) / 20f);
        else
            sensor.AddObservation(Vector3.zero);

        // Self position & velocity
        sensor.AddObservation(transform.localPosition / 20f);
        sensor.AddObservation(rb.linearVelocity / 10f);

        // Raycasts
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        foreach (var dir in rayDirs)
        {
            if (Physics.Raycast(origin, transform.TransformDirection(dir),
                out RaycastHit hit, maxRayDist, obstacleMask))
            {
                sensor.AddObservation(hit.distance / maxRayDist);
            }
            else
            {
                sensor.AddObservation(1f);
            }
        }

        sensor.AddObservation(grounded ? 1f : 0f);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        grounded = Physics.CheckSphere(transform.position + Vector3.down * 0.1f, 0.25f, obstacleMask);

        int move = actions.DiscreteActions[0];
        int jump = actions.DiscreteActions[1];

        Vector3 dir = Vector3.zero;
        switch (move)
        {
            case 1: dir = Vector3.forward; break;
            case 2: dir = Vector3.back; break;
            case 3: dir = Vector3.right; break;
            case 4: dir = Vector3.left; break;
        }

        rb.linearVelocity = new Vector3(
            dir.x * moveSpeed,
            rb.linearVelocity.y,
            dir.z * moveSpeed
        );

        if (jump == 1 && grounded)
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        ApplyRewards();
    }

    private void ApplyRewards()
    {
        AddReward(-0.001f); // time penalty

        if (target == null) return;

        float dist = Vector3.Distance(transform.localPosition, target.localPosition);
        float delta = prevDistance - dist;
        AddReward(delta * 0.01f); // reward progress
        prevDistance = dist;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Runner"))
        {
            AddReward(5f);
            EndEpisode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("wall"))
        {
            AddReward(-1f);
        }
    }
}
