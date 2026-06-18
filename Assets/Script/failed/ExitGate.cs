using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExitGate : MonoBehaviour
{
    [Header("Color")]
    public Renderer targetRenderer;
    public Color closedColor = Color.red;
    public Color openColor = Color.yellow;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();
    }

    public void Open()
    {
        IsOpen = true;
        UpdateColor();
    }

    public void Close()
    {
        IsOpen = false;
        UpdateColor();
    }

    private void UpdateColor()
    {
        if (targetRenderer == null) return;

        targetRenderer.material.color = IsOpen ? openColor : closedColor;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsOpen) return;

        SurvivorAgent survivor = other.GetComponent<SurvivorAgent>();

        if (survivor == null) return;
        if (survivor.IsFrozen || survivor.IsEscaped || survivor.IsDead) return;

        survivor.Escape();
    }
}