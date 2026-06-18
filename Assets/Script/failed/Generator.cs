using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class Generator : MonoBehaviour
{
    [Header("Repair")]
    public float requiredRepairProgress = 5f;
    public float repairSpeed = 1f;

    [Header("Color")]
    public Renderer targetRenderer;
    public Color notRepairedColor = Color.black;
    public Color repairingColor = Color.magenta;
    public Color repairedColor = Color.green;

    private float repairProgress;
    private int repairingCount;

    public bool IsRepaired { get; private set; }
    public float RepairProgress01 => repairProgress / requiredRepairProgress;

    private TrainingEnvironment environment;

    private void Awake()
    {
        environment = GetComponentInParent<TrainingEnvironment>();

        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();
    }

    private void Update()
    {
        if (IsRepaired) return;

        if (repairingCount > 0)
        {
            repairProgress += repairSpeed * repairingCount * Time.deltaTime;
            UpdateColor();

            if (repairProgress >= requiredRepairProgress)
            {
                CompleteRepair();
            }
        }
        else
        {
            UpdateColor();
        }
    }

    public void ResetGenerator()
    {
        IsRepaired = false;
        repairProgress = 0f;
        repairingCount = 0;

        gameObject.SetActive(true);
        UpdateColor();
    }

    public void StartRepair(SurvivorAgent survivor)
    {
        if (IsRepaired) return;
        if (survivor == null) return;
        if (survivor.IsFrozen || survivor.IsEscaped || survivor.IsDead) return;

        repairingCount++;
        survivor.SetRepairing(true);
        survivor.AddReward(0.01f);
        UpdateColor();
    }

    public void StopRepair(SurvivorAgent survivor)
    {
        repairingCount = Mathf.Max(0, repairingCount - 1);

        if (survivor != null)
            survivor.SetRepairing(false);

        UpdateColor();
    }

    private void CompleteRepair()
    {
        if (IsRepaired) return;

        IsRepaired = true;
        repairProgress = requiredRepairProgress;
        repairingCount = 0;

        UpdateColor();

        if (environment != null)
            environment.OnGeneratorRepaired();
    }

    private void UpdateColor()
    {
        if (targetRenderer == null) return;

        if (IsRepaired)
            targetRenderer.material.color = repairedColor;
        else if (repairingCount > 0)
            targetRenderer.material.color = repairingColor;
        else
            targetRenderer.material.color = notRepairedColor;
    }

    private void OnTriggerEnter(Collider other)
    {
        SurvivorAgent survivor = other.GetComponent<SurvivorAgent>();
        if (survivor == null) return;

        StartRepair(survivor);
    }

    private void OnTriggerExit(Collider other)
    {
        SurvivorAgent survivor = other.GetComponent<SurvivorAgent>();
        if (survivor == null) return;

        StopRepair(survivor);
    }
}
