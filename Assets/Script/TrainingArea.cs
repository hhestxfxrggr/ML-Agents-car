using UnityEngine;

public class TrainingArea : MonoBehaviour
{
    [Header("References")]
    public CarAgent agent;
    public ObstacleSpawner spawner;

    public void ResetArea()
    {
        spawner.ResetSpawner();

        agent.transform.localPosition = Vector3.zero;
        agent.transform.localRotation = Quaternion.identity;
    }
}
