using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.VisualScripting;

public class TrainingEnvironment : MonoBehaviour
{
    [Header("Agents")]
    public SurvivorAgent[] survivors;
    public KillerAgent killer;

    [Header("Objects")]
    public Generator[] generators;
    public ExitGate[] exitGates;

    [Header("Spawn Points")]
    public Transform[] survivorSpawnPoints;
    public Transform killerSpawnPoint;

    [Header("Episode")]
    public int requiredGeneratorCount = 3;
    public int maxEnvironmentSteps = 5000;

    private SimpleMultiAgentGroup survivorGroup;
    private SimpleMultiAgentGroup killerGroup;

    private int stepCount;
    private int escapedCount;
    private int frozenCount;
    private int deadCount;
    public int CompletedGeneratorCount { get; private set; }
    public bool IsExitOpen { get; private set; }

    private void Awake()
    {
        survivorGroup = new SimpleMultiAgentGroup();
        killerGroup = new SimpleMultiAgentGroup();

        foreach (SurvivorAgent survivor in survivors)
        {
            survivorGroup.RegisterAgent(survivor);
        }

        killerGroup.RegisterAgent(killer);
    }

    private void Start()
    {
        ResetScene();
    }

    private void FixedUpdate()
    {
        stepCount++;

        if (stepCount >= maxEnvironmentSteps)
        {
            AddSurvivorTeamReward(-0.5f);
            AddKillerReward(0.5f);

            EndEnvironmentEpisode();
        }
    }

    public void ResetScene()
    {
        stepCount = 0;
        escapedCount = 0;
        frozenCount = 0;
        deadCount = 0;

        CompletedGeneratorCount = 0;
        IsExitOpen = false;

        ResetSurvivors();
        ResetKiller();
        ResetGenerators();
        ResetExitGates();
    }

    private void ResetSurvivors()
    {
        for (int i = 0; i < survivors.Length; i++)
        {
            SurvivorAgent survivor = survivors[i];

            survivor.gameObject.SetActive(true);
            survivor.ResetSurvivorState();

            Transform spawn = survivorSpawnPoints[i % survivorSpawnPoints.Length];

            survivor.transform.position = spawn.position;
            survivor.transform.rotation = spawn.rotation;

            Rigidbody rb = survivor.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private void ResetKiller()
    {
        killer.gameObject.SetActive(true);

        killer.transform.position = killerSpawnPoint.position;
        killer.transform.rotation = killerSpawnPoint.rotation;

        Rigidbody rb = killer.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private void ResetGenerators()
    {
        foreach (Generator generator in generators)
        {
            generator.ResetGenerator();
        }
    }

    private void ResetExitGates()
    {
        foreach (ExitGate gate in exitGates)
        {
            gate.Close();
        }
    }

    public void OnGeneratorRepaired()
    {
        CompletedGeneratorCount++;

        AddSurvivorTeamReward(0.5f);
        AddKillerReward(-0.2f);

        if (CompletedGeneratorCount >= requiredGeneratorCount)
        {
            OpenExitGates();
        }
    }

    private void OpenExitGates()
    {
        if (IsExitOpen) return;

        IsExitOpen = true;

        foreach (ExitGate gate in exitGates)
        {
            gate.Open();
        }

        AddSurvivorTeamReward(0.5f);
        AddKillerReward(-0.3f);
    }

    public void OnSurvivorEscaped(SurvivorAgent survivor)
    {
        escapedCount++;

        AddSurvivorTeamReward(1f);
        AddKillerReward(-1f);

        if (escapedCount >= survivors.Length)
        {
            EndEnvironmentEpisode();
        }
    }

    public void OnSurvivorFrozen(SurvivorAgent survivor)
    {
        frozenCount++;

        AddSurvivorTeamReward(-0.3f);
        AddKillerReward(0.5f);

        if (frozenCount >= survivors.Length)
        {
            EndEnvironmentEpisode();
        }
    }

    public void OnSurvivorUnfrozen(SurvivorAgent survivor)
    {
        frozenCount = Mathf.Max(0, frozenCount - 1);

        AddSurvivorTeamReward(0.3f);
        AddKillerReward(-0.1f);
    }

    public void OnKillerCaughtSurvivor(KillerAgent killerAgent, SurvivorAgent survivor)
    {
        AddKillerReward(0.5f);
        AddSurvivorTeamReward(-0.3f);
    }

    private void EndEnvironmentEpisode()
    {
        survivorGroup.EndGroupEpisode();
        killerGroup.EndGroupEpisode();

        ResetScene();
    }

    public Generator GetNearestUnrepairedGenerator(Vector3 position)
    {
        Generator nearest = null;
        float minDistance = float.MaxValue;

        foreach (Generator generator in generators)
        {
            if (generator.IsRepaired) continue;

            float distance = Vector3.Distance(position, generator.transform.position);

            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = generator;
            }
        }

        return nearest;
    }

    public SurvivorAgent GetNearestActiveSurvivor(Vector3 position)
    {
        SurvivorAgent nearest = null;
        float minDistance = float.MaxValue;

        foreach (SurvivorAgent survivor in survivors)
        {
            if (survivor.IsFrozen) continue;
            if (survivor.IsEscaped) continue;
            if (survivor.IsDead) continue;

            float distance = Vector3.Distance(position, survivor.transform.position);

            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = survivor;
            }
        }

        return nearest;
    }

    private void AddSurvivorTeamReward(float reward)
    {
        foreach (SurvivorAgent survivor in survivors)
        {
            if (survivor.IsEscaped) continue;

            survivor.AddReward(reward);
        }
    }

    private void AddKillerReward(float reward)
    {
        killer.AddReward(reward);
    }

    public void OnSurvivorDead(SurvivorAgent survivor)
    {
        deadCount++;

        AddSurvivorTeamReward(-1f);
        AddKillerReward(1f);

        if (deadCount + escapedCount >= survivors.Length)
        {
            EndEnvironmentEpisode();
        }
    }

    public SurvivorAgent GetNearestFrozenSurvivor(Vector3 position, SurvivorAgent requester)
    {
        SurvivorAgent nearest = null;
        float minDistance = float.MaxValue;

        foreach (SurvivorAgent survivor in survivors)
        {
            if (survivor == requester) continue;
            if (!survivor.IsFrozen) continue;
            if (survivor.IsEscaped) continue;
            if (survivor.IsDead) continue;

            float distance = Vector3.Distance(position, survivor.transform.position);

            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = survivor;
            }
        }

        return nearest;
    }
}
