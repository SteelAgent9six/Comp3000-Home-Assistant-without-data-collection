using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float accelerationForce = 800f;
    [SerializeField] private float brakeForce = 600f;
    [SerializeField] private float maxSpeed = 35f;
    [SerializeField] private float turnSpeed = 180f;
    [SerializeField] private float dragWhileTurning = 0.95f;
    
    [Header("Physics Settings")]
    [SerializeField] private float downforce = 20f;
    [SerializeField] private float tractionControl = 0.98f;
    
    private Rigidbody rb;
    private float currentInputForward;
    private float currentInputTurn;
    private float currentTurnAngle;
    
    // Debug variables
    private float lastDebugTime;
    
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        
        if (rb == null)
        {
            Debug.LogError("Rigidbody component missing! Please add a Rigidbody to the car.");
            return;
        }
        
        // Configure rigidbody for better car physics
        rb.mass = 10f;
        rb.linearDamping = 0.3f;
        rb.angularDamping = 0.5f;
        rb.centerOfMass = new Vector3(0, -0.2f, 0);
        
        Debug.Log("SimpleCarController initialized");
    }
    
    private void FixedUpdate()
    {
        if (rb == null) return;
        
        ApplyMovement();
        ApplySteering();
        ApplyDownforce();
        ApplyTractionControl();
        LimitSpeed();
        
        // Debug output every 2 seconds
        if (Time.time - lastDebugTime > 2f)
        {
            Debug.Log($"Speed: {GetCurrentSpeed():F1}, Input Forward: {currentInputForward}, Input Turn: {currentInputTurn}");
            lastDebugTime = Time.time;
        }
    }
    
    public void SetInput(float forwardAmount, float turnAmount)
    {
        currentInputForward = Mathf.Clamp(forwardAmount, -1f, 1f);
        currentInputTurn = Mathf.Clamp(turnAmount, -1f, 1f);
    }
    
    private void ApplyMovement()
    {
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
        
        if (currentInputForward > 0)
        {
            // Accelerating forward
            float force = accelerationForce * currentInputForward;
            
            // Reduce acceleration at high speeds
            if (forwardSpeed > maxSpeed * 0.8f)
            {
                force *= 0.5f;
            }
            
            rb.AddForce(transform.forward * force);
        }
        else if (currentInputForward < 0)
        {
            // Braking or reversing
            float brakeForceApplied = brakeForce * Mathf.Abs(currentInputForward);
            
            if (forwardSpeed > 0.5f)
            {
                // Apply brake force opposite to movement
                rb.AddForce(-transform.forward * brakeForceApplied);
            }
            else if (forwardSpeed > -2f)
            {
                // Reverse when nearly stopped
                rb.AddForce(-transform.forward * brakeForceApplied * 0.5f);
            }
        }
    }
    
    private void ApplySteering()
    {
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
        float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / maxSpeed);
        
        // Reduce steering at high speeds
        float steeringMultiplier = 1f - (speedFactor * 0.7f);
        float targetTurnAngle = currentInputTurn * turnSpeed * steeringMultiplier;
        
        // Smooth steering
        currentTurnAngle = Mathf.Lerp(currentTurnAngle, targetTurnAngle, Time.fixedDeltaTime * 10f);
        
        // Apply torque for turning
        rb.AddTorque(Vector3.up * currentTurnAngle);
        
        // Add drag when turning
        if (Mathf.Abs(currentInputTurn) > 0.1f && Mathf.Abs(forwardSpeed) > 5f)
        {
            rb.linearVelocity *= dragWhileTurning;
        }
    }
    
    private void ApplyDownforce()
    {
        float downforceAmount = downforce * rb.linearVelocity.magnitude;
        rb.AddForce(-transform.up * downforceAmount);
    }
    
    private void ApplyTractionControl()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(rb.linearVelocity);
        localVelocity.x *= tractionControl;
        rb.linearVelocity = transform.TransformDirection(localVelocity);
    }
    
    private void LimitSpeed()
    {
        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }
    }
    
    public float GetCurrentSpeed()
    {
        return rb != null ? rb.linearVelocity.magnitude : 0f;
    }
    
    public float GetMaxSpeed()
    {
        return maxSpeed;
    }
    
    public void ResetCar()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        
        currentInputForward = 0f;
        currentInputTurn = 0f;
        currentTurnAngle = 0f;
        
        Debug.Log("Car reset");
    }
}