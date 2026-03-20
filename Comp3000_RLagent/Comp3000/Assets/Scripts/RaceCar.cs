using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class RaceCar : Agent
{
    [Header("Track")]
    public TrackManager track;

    [Header("Movement")]
    public float moveForce = 15f;
    public float reverseForce = 10f;
    public float turnTorque = 5f;
    public float maxSpeed = 20f;
    public float jumpForce = 5f;

    [Header("Environment")]
    public LayerMask groundMask;
    public LayerMask wallMask;

    private Rigidbody rb;

    private Vector3 startPos;
    private Quaternion startRot;

    private int currentCheckpoint = 0;
    private float episodeTimer;
    private bool grounded;

    private float timeNearCheckpoint = 0f;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        startPos = transform.localPosition;
        startRot = transform.localRotation;
    }

    public override void OnEpisodeBegin()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        transform.localPosition = startPos + new Vector3(
            Random.Range(-1f, 1f),
            0,
            Random.Range(-1f, 1f)
        );

        transform.localRotation = startRot;

        currentCheckpoint = 0;
        episodeTimer = 0f;
        timeNearCheckpoint = 0f;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        Transform cp = track.GetCheckpoint(currentCheckpoint);
        Vector3 toCheckpoint = cp.position - transform.position;

        sensor.AddObservation(toCheckpoint.normalized);
        sensor.AddObservation(toCheckpoint.magnitude / 30f);

        Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);
        sensor.AddObservation(localVel / 10f);

        sensor.AddObservation(transform.forward);
        sensor.AddObservation(grounded ? 1f : 0f);

        sensor.AddObservation(GetRayDistance(transform.forward, 5f));
        sensor.AddObservation(GetRayDistance(-transform.right, 3f));
        sensor.AddObservation(GetRayDistance(transform.right, 3f));
    }

    float GetRayDistance(Vector3 dir, float maxDist)
    {
        if (Physics.Raycast(transform.position, dir, out RaycastHit hit, maxDist, wallMask))
            return hit.distance / maxDist;

        return 1f;
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        grounded = Physics.CheckSphere(
            transform.position + Vector3.down * 0.2f,
            0.3f,
            groundMask
        );

        int move = actions.DiscreteActions[0];
        int jump = actions.DiscreteActions[1];
        int turn = actions.DiscreteActions[2];

        // TURN
        float turnInput = 0f;
        if (turn == 1) turnInput = -1f;
        else if (turn == 2) turnInput = 1f;

        rb.AddTorque(Vector3.up * turnInput * turnTorque, ForceMode.VelocityChange);

        // MOVE
        if (move == 1)
            rb.AddForce(transform.forward * moveForce, ForceMode.Acceleration);
        else if (move == 2)
            rb.AddForce(-transform.forward * reverseForce, ForceMode.Acceleration);

        // Clamp speed
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        if (flatVel.magnitude > maxSpeed)
        {
            Vector3 limited = flatVel.normalized * maxSpeed;
            rb.linearVelocity = new Vector3(limited.x, rb.linearVelocity.y, limited.z);
        }

        // Jump
        if (jump == 1 && grounded)
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        // ===== REWARDS =====
        RewardMovement();

        AddReward(-0.0001f);

        if (rb.linearVelocity.magnitude < 0.2f)
            AddReward(-0.01f); // stronger anti-stuck

        if (Physics.Raycast(transform.position, transform.forward, 1.5f, wallMask))
            AddReward(-0.01f);

        episodeTimer += Time.deltaTime;

        if (episodeTimer > 30f)
        {
            AddReward(-1f);
            EndEpisode();
        }

        if (StepCount > 3000)
            EndEpisode();
    }

    void RewardMovement()
    {
        Transform cp = track.GetCheckpoint(currentCheckpoint);
        Vector3 toCheckpoint = cp.position - transform.position;

        float dist = toCheckpoint.magnitude;

        // 🚫 STOP reward farming at checkpoint
        if (dist < 1.5f)
        {
            timeNearCheckpoint += Time.deltaTime;

            if (timeNearCheckpoint > 2f)
                AddReward(-0.5f); // punish camping

            return;
        }
        else
        {
            timeNearCheckpoint = 0f;
        }

        Vector3 dir = toCheckpoint.normalized;
        Vector3 velocity = rb.linearVelocity;

        if (velocity.magnitude > 0.1f)
        {
            Vector3 velDir = velocity.normalized;

            float forwardProgress = Vector3.Dot(velDir, dir);
            AddReward(forwardProgress * 0.01f);

            float alignment = Vector3.Dot(transform.forward, dir);
            AddReward(alignment * 0.005f);

            float sideways = Vector3.Dot(velDir, transform.right);
            AddReward(-Mathf.Abs(sideways) * 0.01f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Checkpoint"))
        {
            Transform expected = track.GetCheckpoint(currentCheckpoint);

            if (other.transform == expected)
            {
                AddReward(5f);

                currentCheckpoint++;
                timeNearCheckpoint = 0f;

                if (currentCheckpoint >= track.TotalCheckpoints())
                {
                    AddReward(10f);
                    EndEpisode();
                }
            }
        }

        if (other.CompareTag("Goal"))
        {
            AddReward(10f);
            EndEpisode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & wallMask) != 0)
        {
            AddReward(-0.5f);
        }
    }
}