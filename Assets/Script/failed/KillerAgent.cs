using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class KillerAgent : Agent
{
    [Header("Move")]
    public float moveSpeed = 5.5f;
    public float maxSpeed = 6.5f;

    private Rigidbody rb;
    private TrainingEnvironment environment;

    private float lastSurvivorDistance = 999f;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        environment = GetComponentInParent<TrainingEnvironment>();
    }

    public override void OnEpisodeBegin()
    {
        lastSurvivorDistance = 999f;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(rb.linearVelocity.x);
        sensor.AddObservation(rb.linearVelocity.z);

        sensor.AddObservation(environment.CompletedGeneratorCount);
        sensor.AddObservation(environment.IsExitOpen ? 1f : 0f);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        float x = actions.ContinuousActions[0];
        float z = actions.ContinuousActions[1];

        Vector3 dir = new Vector3(x, 0f, z).normalized;

        rb.AddForce(dir * moveSpeed, ForceMode.VelocityChange);

        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        AddReward(-0.0005f);
        RewardMoveToSurvivor();
    }

    private void RewardMoveToSurvivor()
    {
        SurvivorAgent target = environment.GetNearestActiveSurvivor(transform.position);
        if (target == null) return;

        float currentDistance = Vector3.Distance(transform.position, target.transform.position);

        if (currentDistance < lastSurvivorDistance)
            AddReward(0.001f);
        else
            AddReward(-0.0005f);

        lastSurvivorDistance = currentDistance;
    }

    private void OnCollisionEnter(Collision collision)
    {
        SurvivorAgent survivor = collision.gameObject.GetComponent<SurvivorAgent>();

        if (survivor == null) return;
        if (survivor.IsFrozen || survivor.IsEscaped || survivor.IsDead) return;

        survivor.Freeze();

        AddReward(1f);
        environment.OnKillerCaughtSurvivor(this, survivor);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        ActionSegment<float> actions = actionsOut.ContinuousActions;

        actions[0] = Input.GetAxisRaw("Horizontal");
        actions[1] = Input.GetAxisRaw("Vertical");
    }
}
