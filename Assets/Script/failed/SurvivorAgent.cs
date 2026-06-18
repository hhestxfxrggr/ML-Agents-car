using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class SurvivorAgent : Agent
{
    [Header("Move")]
    public float moveSpeed = 5f;
    public float maxSpeed = 6f;

    [Header("State")]
    public int maxFreezeCount = 3;

    [Header("Color")]
    public Renderer targetRenderer;
    public Color normalColor = Color.green;
    public Color repairingColor = Color.magenta;
    public Color frozenColor = new Color(0.4f, 0.85f, 1f);

    [Header("Rescue")]
    public float rescueRequiredTime = 3f;
    public float rescueRange = 2f;

    private float rescueProgress;
    private SurvivorAgent rescuingTarget;

    public bool IsBeingRescued { get; private set; }
    public float RescueProgress01 => rescueProgress / rescueRequiredTime;

    private Rigidbody rb;
    private TrainingEnvironment environment;

    private float lastGeneratorDistance = 999f;

    public bool IsFrozen { get; private set; }
    public bool IsEscaped { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsRepairing { get; private set; }

    public int FreezeCount { get; private set; }

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        environment = GetComponentInParent<TrainingEnvironment>();

        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();
    }

    public override void OnEpisodeBegin()
    {
        ResetSurvivorState();
    }

    public void ResetSurvivorState()
    {
        IsFrozen = false;
        IsEscaped = false;
        IsDead = false;
        IsRepairing = false;
        FreezeCount = 0;
        lastGeneratorDistance = 999f;

        gameObject.SetActive(true);

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        UpdateColor();
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(rb.linearVelocity.x);
        sensor.AddObservation(rb.linearVelocity.z);

        sensor.AddObservation(environment.CompletedGeneratorCount);
        sensor.AddObservation(environment.IsExitOpen ? 1f : 0f);

        sensor.AddObservation(IsFrozen ? 1f : 0f);
        sensor.AddObservation(IsRepairing ? 1f : 0f);
        sensor.AddObservation(IsDead ? 1f : 0f);
        sensor.AddObservation(IsBeingRescued ? 1f : 0f);
        sensor.AddObservation(RescueProgress01);

        sensor.AddObservation(FreezeCount);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (IsFrozen || IsEscaped || IsDead)
        {
            AddReward(-0.0005f);
            return;
        }

        float x = actions.ContinuousActions[0];
        float z = actions.ContinuousActions[1];

        Vector3 dir = new Vector3(x, 0f, z).normalized;

        rb.AddForce(dir * moveSpeed, ForceMode.VelocityChange);

        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        AddReward(-0.0005f);
        RewardMoveToGenerator();
        TryRescueFrozenSurvivor();
    }

    private void RewardMoveToGenerator()
    {
        if (environment.IsExitOpen) return;

        Generator nearest = environment.GetNearestUnrepairedGenerator(transform.position);
        if (nearest == null) return;

        float currentDistance = Vector3.Distance(transform.position, nearest.transform.position);

        if (currentDistance < lastGeneratorDistance)
            AddReward(0.001f);
        else
            AddReward(-0.0005f);

        lastGeneratorDistance = currentDistance;
    }

    public void SetRepairing(bool value)
    {
        if (IsFrozen || IsEscaped || IsDead)
        {
            IsRepairing = false;
        }
        else
        {
            IsRepairing = value;
        }

        UpdateColor();
    }

    public void Escape()
    {
        if (IsFrozen || IsEscaped || IsDead) return;

        IsEscaped = true;
        IsRepairing = false;

        StopMovement();

        AddReward(2f);
        environment.OnSurvivorEscaped(this);

        gameObject.SetActive(false);
    }

    public void Freeze()
    {
        if (IsFrozen || IsEscaped || IsDead) return;

        ResetRescue();

        FreezeCount++;
        IsFrozen = true;
        IsRepairing = false;

        StopMovement();

        AddReward(-1f);
        UpdateColor();

        environment.OnSurvivorFrozen(this);

        if (FreezeCount >= maxFreezeCount)
        {
            Die();
        }
    }

    public void Unfreeze()
    {
        if (!IsFrozen || IsEscaped || IsDead) return;

        IsFrozen = false;
        IsBeingRescued = false;

        AddReward(0.3f);
        UpdateColor();

        environment.OnSurvivorUnfrozen(this);
    }

    public void Die()
    {
        if (IsDead) return;

        ResetRescue();

        IsDead = true;
        IsFrozen = false;
        IsRepairing = false;
        IsBeingRescued = false;

        StopMovement();

        AddReward(-2f);
        environment.OnSurvivorDead(this);

        gameObject.SetActive(false);
    }

    private void StopMovement()
    {
        if (rb == null) return;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    private void UpdateColor()
    {
        if (targetRenderer == null) return;

        if (IsFrozen)
            targetRenderer.material.color = frozenColor;
        else if (IsRepairing)
            targetRenderer.material.color = repairingColor;
        else
            targetRenderer.material.color = normalColor;
    }

    private void TryRescueFrozenSurvivor() //구출 함수
    {
        SurvivorAgent target = environment.GetNearestFrozenSurvivor(transform.position, this);

        if (target == null)
        {
            ResetRescue();
            return;
        }

        float distance = Vector3.Distance(transform.position, target.transform.position);

        if (distance > rescueRange)
        {
            ResetRescue();
            return;
        }

        rescuingTarget = target;
        target.SetBeingRescued(true);

        rescueProgress += Time.fixedDeltaTime;

        AddReward(0.002f);

        if (rescueProgress >= rescueRequiredTime)
        {
            target.Unfreeze();

            AddReward(0.5f);

            ResetRescue();
        }
    }

    private void ResetRescue()
    {
        if (rescuingTarget != null)
        {
            rescuingTarget.SetBeingRescued(false);
        }

        rescuingTarget = null;
        rescueProgress = 0f;
    }

    public void SetBeingRescued(bool value)
    {
        IsBeingRescued = value;

    }
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        ActionSegment<float> actions = actionsOut.ContinuousActions;

        actions[0] = Input.GetAxisRaw("Horizontal");
        actions[1] = Input.GetAxisRaw("Vertical");
    }
}
