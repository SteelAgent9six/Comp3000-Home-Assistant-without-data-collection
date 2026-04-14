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

    [Header("Normalisation")]
    public float posNormScale = 20f;
    public float velNormScale = 10f;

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
            (Vector3.forward - Vector3.right).normalized,
            (Vector3.back  + Vector3.right).normalized, 
            (Vector3.back  - Vector3.right).normalized   
        };
    }

    private void FixedUpdate()
    {
        grounded = Physics.CheckSphere(
            transform.position + Vector3.down * 0.1f, 0.25f, obstacleMask);
    }

    public override void OnEpisodeBegin()
    {
        CurrentEpisode++;

        rb.linearVelocity  = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        transform.localPosition = startPos;
        transform.localRotation = startRot;

        prevDistance = target != null
            ? Vector3.Distance(transform.localPosition, target.localPosition)
            : 0f;
    }

//observations:
    public override void CollectObservations(VectorSensor sensor)
    {
        if (target != null)
            sensor.AddObservation((target.localPosition - transform.localPosition) / posNormScale);
        else
            sensor.AddObservation(Vector3.zero);

        sensor.AddObservation(transform.localPosition / posNormScale);
        sensor.AddObservation(rb.linearVelocity / velNormScale);

        Vector3 origin = transform.position + Vector3.up * 0.2f;
        foreach (var dir in rayDirs)
        {
            if (Physics.Raycast(origin, transform.TransformDirection(dir),
                out RaycastHit hit, maxRayDist, obstacleMask))
                sensor.AddObservation(hit.distance / maxRayDist);
            else
                sensor.AddObservation(1f);
        }

        sensor.AddObservation(grounded ? 1f : 0f);
    }

//reward and action handling:
    public override void OnActionReceived(ActionBuffers actions)
    {

        int move = actions.DiscreteActions[0];
        int jump = actions.DiscreteActions[1];

        Vector3 dir = move switch
        {
            1 => Vector3.forward,
            2 => Vector3.back,
            3 => Vector3.right,
            4 => Vector3.left,
            5 => (Vector3.forward + Vector3.right).normalized,
            6 => (Vector3.forward - Vector3.right).normalized,
            7 => (Vector3.back    + Vector3.right).normalized,
            8 => (Vector3.back    - Vector3.right).normalized,
            _ => Vector3.zero
        };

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
        AddReward(-0.001f); 

        if (target == null) return;

        float dist  = Vector3.Distance(transform.localPosition, target.localPosition);
        float delta = prevDistance - dist;
        AddReward(delta * 0.01f);
        prevDistance = dist;
    }

//collision events:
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
            AddReward(-0.1f);
    }
}