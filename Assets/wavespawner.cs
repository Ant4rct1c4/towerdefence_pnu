using System.Collections;
using UnityEngine;

public class WaveSpawner : MonoBehaviour
{
    [SerializeField] private EnemyMover goblinPrefab;
    [SerializeField] private Transform waypoints;
    [SerializeField] private float spawnInterval = 1f;

    private IEnumerator Start()
    {
        if (goblinPrefab == null || waypoints == null || waypoints.childCount == 0)
        {
            Debug.LogError("Assign Goblin Prefab and Waypoints.", this);
            yield break;
        }

        for (int i = 0; i < 3; i++)
        {
            EnemyMover enemy = Instantiate(goblinPrefab);
            enemy.SetRoute(waypoints);
            yield return new WaitForSeconds(spawnInterval);
        }
    }
}