using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    private const int GoblinCost = 10, OrcCost = 25, GhostCost = 20;
    private readonly Dictionary<EnemyMover, Stack<EnemyMover>> free = new Dictionary<EnemyMover, Stack<EnemyMover>>();
    private readonly Dictionary<EnemyMover, EnemyMover> source = new Dictionary<EnemyMover, EnemyMover>();
    private Phase phase = Phase.Menu;
    private int round = 1;
    private bool won;
    private bool stress;
    private bool Ready => goblinPrefab != null && orcPrefab != null && ghostPrefab != null &&
                          waypoints != null && waypoints.childCount >= 2;
    private int Budget => 30 + (round - 1) * 15;
    private bool BaseLost => BaseHealth.Instance != null && BaseHealth.Instance.Health <= 0;

    private void Awake() { instance = this; }

    private void Start()
    {
        if (!Ready) return;
        Warm(goblinPrefab, 17);
        Warm(orcPrefab, 17);
        Warm(ghostPrefab, 16);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private Stack<EnemyMover> GetStack(EnemyMover prefab)
    {
        if (!free.TryGetValue(prefab, out var stack))
        {
            stack = new Stack<EnemyMover>();
            free.Add(prefab, stack);
        }
        return stack;
    }

    private EnemyMover Create(EnemyMover prefab)
    {
        EnemyMover enemy = Instantiate(prefab, transform);
        enemy.gameObject.SetActive(false);
        source.Add(enemy, prefab);
        return enemy;
    }

    private void Warm(EnemyMover prefab, int count)
    {
        var stack = GetStack(prefab);
        for (int i = 0; i < count; i++) stack.Push(Create(prefab));
    }

    private void Spawn(EnemyMover prefab)
    {
        var stack = GetStack(prefab);
        EnemyMover enemy = stack.Count > 0 ? stack.Pop() : Create(prefab);
        enemy.PrepareForSpawn(waypoints, Recycle);
        enemy.gameObject.SetActive(true);
    }

    private void Recycle(EnemyMover enemy)
    {
        enemy.gameObject.SetActive(false);
        if (source.TryGetValue(enemy, out var prefab)) GetStack(prefab).Push(enemy);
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
        if (!Ready)
        {
            Debug.LogError("Assign Goblin, Orc, Ghost and Waypoints.", this);
            yield break;
        }
        phase = Phase.Battle;
        var queue = BuildQueue();
        var delay = new WaitForSeconds(Mathf.Max(0.05f, spawnInterval));
        while (queue.Count > 0 && !BaseLost)
        {
            Spawn(queue.Dequeue());
            if (queue.Count > 0) yield return delay;
        }
        while (EnemyMover.Active.Count > 0 && !BaseLost) yield return null;

        if (BaseLost)
        {
            while (EnemyMover.Active.Count > 0) Recycle(EnemyMover.Active[0]);
            phase = Phase.GameOver;
        }
        else if (round >= totalRounds)
        {
            won = true;
            phase = Phase.GameOver;
        }
        else phase = Phase.RoundEnd;
    }

    private IEnumerator RunStress()
    {
        TowerPlacement builder = FindFirstObjectByType<TowerPlacement>();
        if (!Ready || builder == null || !builder.PlaceStressTowers(20))
        {
            Debug.LogError("Stress test needs all prefabs, Waypoints and 20 grass cells.", this);
            yield break;
        }

        stress = true;
        phase = Phase.Battle;
        EnemyMover[] types = { goblinPrefab, orcPrefab, ghostPrefab };
        for (int i = 0; i < 50; i++) Spawn(types[i % types.Length]);
        Debug.Log("Stress start: towers=20, active enemies=" + EnemyMover.Active.Count);
        while (EnemyMover.Active.Count > 0) yield return null;
        phase = Phase.RoundEnd;
        Debug.Log("Stress finished: reached RoundEnd, active enemies=0");
    }

    private void RestartButton(Rect rect)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
        {
            if (GUI.Button(rect, "Restart")) SceneManager.LoadScene(scene.buildIndex);
        }
        else GUI.Label(rect, "Stop Play to restart");
    }

    private void OnGUI()
    {
        float x = Screen.width - 218f;
        string header = stress ? "Stress test | 20 towers" : "Round " + round + " / " + totalRounds + " | Budget " + Budget;
        GUI.Box(new Rect(x, 12, 206, 106), header);
        Rect primary = new Rect(x + 8, 41, 190, 30);
        Rect secondary = new Rect(x + 8, 78, 190, 30);

        switch (phase)
        {
            case Phase.Menu:
                if (GUI.Button(primary, "Start game")) phase = Phase.Preparation;
                if (GUI.Button(secondary, "Stress test: 20 + 50")) StartCoroutine(RunStress());
                break;
            case Phase.Preparation:
                if (GUI.Button(primary, "Start wave")) StartCoroutine(RunWave());
                break;
            case Phase.Battle:
                GUI.Label(primary, "Active enemies: " + EnemyMover.Active.Count);
                break;
            case Phase.RoundEnd:
                if (stress)
                {
                    GUI.Label(primary, "Stress round finished");
                    RestartButton(secondary);
                }
                else if (GUI.Button(primary, "Next round"))
                {
                    round++;
                    phase = Phase.Preparation;
                }
                break;
            case Phase.GameOver:
                GUI.Label(primary, won ? "Victory!" : "Game over");
                RestartButton(secondary);
                break;
        }
    }
}