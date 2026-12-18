using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveSpawner : MonoBehaviour
{
    private enum Phase { Menu, Preparation, Battle, RoundEnd, GameOver }
    private static WaveSpawner instance;
    public static bool CanBuild => instance != null && instance.phase == Phase.Preparation;

    [SerializeField] private EnemyMover goblinPrefab;
    [SerializeField] private EnemyMover orcPrefab;
    [SerializeField] private EnemyMover ghostPrefab;
    [SerializeField] private Transform waypoints;
    [SerializeField] private float spawnInterval = 1f;
    [SerializeField] private int totalRounds = 10;

    private const int GoblinCost = 10;
    private const int OrcCost = 25;
    private const int GhostCost = 20;
    private Phase phase = Phase.Menu;
    private int round = 1;
    private bool won;
    private int Budget => 30 + (round - 1) * 15;
    private bool BaseLost => BaseHealth.Instance != null && BaseHealth.Instance.Health <= 0;

    private void Awake() { instance = this; }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private Queue<EnemyMover> BuildQueue()
    {
        var queue = new Queue<EnemyMover>();
        int remaining = Budget;
        while (remaining >= GoblinCost)
        {
            int preferred = (round - 1 + queue.Count) % 3;
            if (round > 1 && preferred == 1 && remaining >= OrcCost)
            {
                queue.Enqueue(orcPrefab);
                remaining -= OrcCost;
            }
            else if (round > 1 && preferred == 2 && remaining >= GhostCost)
            {
                queue.Enqueue(ghostPrefab);
                remaining -= GhostCost;
            }
            else
            {
                queue.Enqueue(goblinPrefab);
                remaining -= GoblinCost;
            }
        }
        return queue;
    }

    private IEnumerator RunWave()
    {
        if (goblinPrefab == null || orcPrefab == null || ghostPrefab == null ||
            waypoints == null || waypoints.childCount < 2)
        {
            Debug.LogError("Assign all three enemy prefabs and Waypoints.", this);
            yield break;
        }

        phase = Phase.Battle;
        Queue<EnemyMover> queue = BuildQueue();
        var delay = new WaitForSeconds(Mathf.Max(0.05f, spawnInterval));
        while (queue.Count > 0 && !BaseLost)
        {
            EnemyMover enemy = Instantiate(queue.Dequeue());
            enemy.SetRoute(waypoints);
            if (queue.Count > 0) yield return delay;
        }

        while (EnemyMover.Active.Count > 0 && !BaseLost) yield return null;

        if (BaseLost)
        {
            while (EnemyMover.Active.Count > 0)
            {
                GameObject enemy = EnemyMover.Active[0].gameObject;
                enemy.SetActive(false);
                Destroy(enemy);
            }
            phase = Phase.GameOver;
        }
        else if (round >= totalRounds)
        {
            won = true;
            phase = Phase.GameOver;
        }
        else phase = Phase.RoundEnd;
    }

    private void OnGUI()
    {
        float x = Screen.width - 218f;
        GUI.Box(new Rect(x, 12, 206, 70), "Round " + round + " / " + totalRounds + " | Budget " + Budget);
        Rect button = new Rect(x + 8, 41, 190, 30);

        switch (phase)
        {
            case Phase.Menu:
                if (GUI.Button(button, "Start game")) phase = Phase.Preparation;
                break;
            case Phase.Preparation:
                if (GUI.Button(button, "Start wave")) StartCoroutine(RunWave());
                break;
            case Phase.Battle:
                GUI.Label(button, "Wave in progress");
                break;
            case Phase.RoundEnd:
                if (GUI.Button(button, "Next round"))
                {
                    round++;
                    phase = Phase.Preparation;
                }
                break;
            case Phase.GameOver:
                GUI.Label(button, won ? "Victory!" : "Game over");
                break;
        }
    }
}