using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class RaceCar : Agent
{
    [Header("Track References")]
    [SerializeField] private TrackCheckpoints trackCheckpoints;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Raycast Settings")]
    [SerializeField] private float rayLength = 15f;
    [SerializeField] private LayerMask trackLayerMask;

    [Header("Reward Settings")]
    [SerializeField] private float timePenalty = -0.001f;
    [SerializeField] private float wallCollisionPenalty = -0.5f;
    [SerializeField] private float wrongCheckpointPenalty = -0.3f;
    [SerializeField] private float checkpointReward = 1.0f;

    [Header("Episode Limits")]
    [SerializeField] private int maxSteps = 100000;
    [SerializeField] private float maxEpisodeTime = 40f;
    [SerializeField] private float stuckSpeedThreshold = 0.5f;
    [SerializeField] private float stuckTimeThreshold = 2.5f;

    private Rigidbody rb;

    private float episodeStartTime;
    private int lastCheckpointPassed = -1;
    private int stepCount;
    private float stuckTimer = 0f;

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    private float prevDistanceToNextCheckpoint = 0f;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();

        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        if (trackCheckpoints != null)
        {
            trackCheckpoints.OnCorrectCheckpointPassed += OnCorrectCheckpoint;
            trackCheckpoints.OnWrongCheckpointPassed += OnWrongCheckpoint;
        }
    }

    private void OnDestroy()
    {
        if (trackCheckpoints != null)
        {
            trackCheckpoints.OnCorrectCheckpointPassed -= OnCorrectCheckpoint;
            trackCheckpoints.OnWrongCheckpointPassed -= OnWrongCheckpoint;
        }
    }

    private void OnCorrectCheckpoint(object sender, TrackCheckpoints.CheckpointEventArgs e)
    {
        if (e.carTransform != transform) return;

        int checkpointNumber = e.checkpointIndex;

        if (checkpointNumber == lastCheckpointPassed) return;

        lastCheckpointPassed = checkpointNumber;

        AddReward(checkpointReward);

        stuckTimer = 0f;

        Transform next = trackCheckpoints.GetNextCheckpoint(transform);
        if (next != null)
            prevDistanceToNextCheckpoint = Vector3.Distance(transform.position, next.position);
    }

    private void OnWrongCheckpoint(object sender, TrackCheckpoints.CheckpointEventArgs e)
    {
        if (e.carTransform != transform) return;

        AddReward(wrongCheckpointPenalty);
    }

    public override void OnEpisodeBegin()
    {
        transform.position = spawnPosition;
        transform.rotation = spawnRotation;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        trackCheckpoints.ResetCheckpoints();

        episodeStartTime = Time.time;
        lastCheckpointPassed = -1;
        stepCount = 0;
        stuckTimer = 0f;

        Transform next = trackCheckpoints.GetNextCheckpoint(transform);
        prevDistanceToNextCheckpoint = next != null
            ? Vector3.Distance(transform.position, next.position)
            : 0f;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(Mathf.Clamp01(rb.linearVelocity.magnitude / 10f));
        sensor.AddObservation(rb.angularVelocity.y / 8f);

        Transform nextCheckpoint = trackCheckpoints.GetNextCheckpoint(transform);
        if (nextCheckpoint != null)
        {
            Vector3 dir = nextCheckpoint.position - transform.position;
            Vector3 dirNorm = dir.normalized;

            sensor.AddObservation(dirNorm);
            sensor.AddObservation(Mathf.Clamp01(dir.magnitude / 40f));
            sensor.AddObservation(Vector3.Dot(transform.forward, dirNorm));
            sensor.AddObservation(Vector3.Dot(transform.right, dirNorm));
        }
        else
        {
            sensor.AddObservation(Vector3.forward);
            sensor.AddObservation(1f);
            sensor.AddObservation(1f);
            sensor.AddObservation(0f);
        }

        AddRayObservation(sensor, transform.forward);
        AddRayObservation(sensor, Quaternion.Euler(0, -35, 0) * transform.forward);
        AddRayObservation(sensor, Quaternion.Euler(0, 35, 0) * transform.forward);

        sensor.AddObservation(trackCheckpoints.GetProgressThroughLap(transform));
        sensor.AddObservation((float)stepCount / maxSteps);

        float elapsed = Time.time - episodeStartTime;
        sensor.AddObservation(Mathf.Clamp01((maxEpisodeTime - elapsed) / maxEpisodeTime));
    }

    private void AddRayObservation(VectorSensor sensor, Vector3 dir)
    {
        Vector3 origin = transform.position + Vector3.up * 0.3f;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, rayLength, trackLayerMask))
        {
            sensor.AddObservation(hit.distance / rayLength);
            sensor.AddObservation(1f);
        }
        else
        {
            sensor.AddObservation(1f);
            sensor.AddObservation(0f);
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        stepCount++;

        int move = actions.DiscreteActions[0];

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

        ApplyRewardsAndTermination();
    }

    private void ApplyRewardsAndTermination()
    {
        AddReward(timePenalty);

        Transform next = trackCheckpoints.GetNextCheckpoint(transform);
        if (next != null)
        {
            float dist = Vector3.Distance(transform.position, next.position);
            float delta = prevDistanceToNextCheckpoint - dist;

            AddReward(delta * 0.01f);

            prevDistanceToNextCheckpoint = dist;
        }

        float speed = rb.linearVelocity.magnitude;
        if (speed < stuckSpeedThreshold)
        {
            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer > stuckTimeThreshold)
            {
                AddReward(-1f);
                EndEpisode();
                return;
            }
        }
        else
        {
            stuckTimer = 0f;
        }

        float elapsed = Time.time - episodeStartTime;
        if (stepCount >= maxSteps || elapsed >= maxEpisodeTime)
        {
            EndEpisode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            AddReward(wallCollisionPenalty);
            EndEpisode();
        }
    }
}
