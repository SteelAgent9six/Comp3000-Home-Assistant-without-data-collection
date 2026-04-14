using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class RaceCar : Agent
{
    [Header("Track References")]
    [SerializeField] private TrackCheckpoints trackCheckpoints;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 14f;
    [SerializeField] private float turnSpeed = 120f;

    [Header("Raycast Settings")]
    [SerializeField] private float rayLength = 15f;
    [SerializeField] private LayerMask wall;
    [SerializeField] private int rays360 = 12;

    [Header("Reward Settings")]
    [SerializeField] private float timePenalty = -0.001f;     
    [SerializeField] private float wallPenalty = -0.3f;
    [SerializeField] private float wrongCheckpointPenalty = -0.3f;
    [SerializeField] private float checkpointReward = 1.0f;
    [SerializeField] private float progressRewardScale = 0.1f;

    [Header("Episode Limits")]
    [SerializeField] private int maxSteps = 100000;
    [SerializeField] private float maxEpisodeTime = 40f;
    [SerializeField] private float stuckSpeedThreshold = 1.2f;
    [SerializeField] private float stuckTimeThreshold = 3f;   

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
            trackCheckpoints.OnWrongCheckpointPassed  += OnWrongCheckpoint;
        }
    }

//checkpoint events:
    private void OnDestroy()
    {
        if (trackCheckpoints != null)
        {
            trackCheckpoints.OnCorrectCheckpointPassed -= OnCorrectCheckpoint;
            trackCheckpoints.OnWrongCheckpointPassed  -= OnWrongCheckpoint;
        }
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

        rb.linearVelocity  = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        trackCheckpoints.ResetCheckpoints();

        episodeStartTime  = Time.time;
        lastCheckpointPassed = -1;
        stepCount  = 0;
        stuckTimer = 0f;

        RefreshNextCheckpointDistance();
    }

    private void OnCorrectCheckpoint(object sender, TrackCheckpoints.CheckpointEventArgs e)
    {
        if (e.carTransform != transform) return;
        if (e.checkpointIndex == lastCheckpointPassed) return;

        lastCheckpointPassed = e.checkpointIndex;
        AddReward(checkpointReward);
        stuckTimer = 0f;

        RefreshNextCheckpointDistance();
    }

    private void RefreshNextCheckpointDistance()
    {
        Transform next = trackCheckpoints.GetNextCheckpoint(transform);
        prevDistanceToNextCheckpoint = next != null
            ? Vector3.Distance(transform.position, next.position)
            : 0f;
    }
    
//observations:
    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(Mathf.Clamp01(rb.linearVelocity.magnitude / moveSpeed));
        sensor.AddObservation(rb.angularVelocity.y / 8f);                              

        Transform nextCheckpoint = trackCheckpoints.GetNextCheckpoint(transform);
        if (nextCheckpoint != null)
        {
            Vector3 dir     = nextCheckpoint.position - transform.position;
            Vector3 dirNorm = dir.normalized;

            sensor.AddObservation(dirNorm);                                   
            sensor.AddObservation(Mathf.Clamp01(dir.magnitude / 40f));        
            sensor.AddObservation(Vector3.Dot(transform.forward, dirNorm));   
            sensor.AddObservation(Vector3.Dot(transform.right,   dirNorm));   
        }
        else
        {
            sensor.AddObservation(Vector3.forward); 
            sensor.AddObservation(1f);              
            sensor.AddObservation(1f);              
            sensor.AddObservation(0f);             
        }

        Add360Rays(sensor, rays360); 

        sensor.AddObservation(trackCheckpoints.GetProgressThroughLap(transform));
        sensor.AddObservation((float)stepCount / maxSteps);                        

        float elapsed = Time.time - episodeStartTime;
        sensor.AddObservation(Mathf.Clamp01((maxEpisodeTime - elapsed) / maxEpisodeTime)); 
    }

    private void Add360Rays(VectorSensor sensor, int rayCount)
    {
        Vector3 origin = transform.position + Vector3.up * 0.3f;
        for (int i = 0; i < rayCount; i++)
        {
            float angle = (360f / rayCount) * i;
            Vector3 dir = Quaternion.Euler(0, angle, 0) * transform.forward;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, rayLength, wall))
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
    }

//actions:
    public override void OnActionReceived(ActionBuffers actions)
    {
        stepCount++;

        int throttle = actions.DiscreteActions[0];
        int steer    = actions.DiscreteActions[1];

        float turnDir = steer switch { 1 => -1f, 2 => 1f, _ => 0f };
        transform.Rotate(0f, turnDir * turnSpeed * Time.fixedDeltaTime, 0f);

        float throttleDir = throttle switch { 1 => 1f, 2 => -0.5f, _ => 0f };
        Vector3 move = transform.forward * throttleDir * moveSpeed;

        rb.linearVelocity = new Vector3(move.x, rb.linearVelocity.y, move.z);

        ApplyRewardsAndTermination();
    }

//rewards and termination:
    private void ApplyRewardsAndTermination()
    {
        AddReward(timePenalty);

        Transform next = trackCheckpoints.GetNextCheckpoint(transform);
        if (next != null)
        {
            float dist  = Vector3.Distance(transform.position, next.position);
            float delta = prevDistanceToNextCheckpoint - dist;
            AddReward(delta * progressRewardScale);
            prevDistanceToNextCheckpoint = dist;
        }

        if (rb.linearVelocity.magnitude < stuckSpeedThreshold)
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
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
            AddReward(wallPenalty);
    }
}