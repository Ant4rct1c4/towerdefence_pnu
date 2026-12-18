using UnityEngine;

public class ShotPool : MonoBehaviour
{
    public static ShotPool Instance { get; private set; }
    [SerializeField] private GameObject shotPrefab;
    [SerializeField] private int capacity = 160;

    private struct Flight
    {
        public GameObject visual;
        public EnemyMover target;
        public int targetVersion;
        public Vector3 origin;
        public Vector3 destination;
        public TowerAttack.TowerKind kind;
        public int damage;
        public float elapsed;
        public float duration;
    }

    private Flight[] flights;

    private void Awake()
    {
        Instance = this;
        if (shotPrefab == null) return;
        flights = new Flight[Mathf.Max(1, capacity)];
        for (int i = 0; i < flights.Length; i++)
        {
            GameObject visual = Instantiate(shotPrefab, transform);
            visual.transform.localScale *= 0.35f;
            visual.SetActive(false);
            flights[i].visual = visual;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool TryFire(Vector3 from, EnemyMover target, TowerAttack.TowerKind kind, int damage)
    {
        if (flights == null || target == null || !target.IsAlive) return false;
        for (int i = 0; i < flights.Length; i++)
        {
            if (flights[i].visual.activeSelf) continue;
            Vector3 to = target.transform.position;
            flights[i].target = target;
            flights[i].targetVersion = target.SpawnVersion;
            flights[i].origin = from;
            flights[i].destination = to;
            flights[i].kind = kind;
            flights[i].damage = damage;
            flights[i].elapsed = 0f;
            flights[i].duration = Mathf.Clamp(Vector3.Distance(from, to) / 9f, 0.12f, 0.42f);
            flights[i].visual.transform.position = from;
            flights[i].visual.SetActive(true);
            return true;
        }
        return false;
    }

    private void Update()
    {
        if (flights == null) return;
        for (int i = 0; i < flights.Length; i++)
        {
            Flight shot = flights[i];
            if (!shot.visual.activeSelf) continue;
            if (shot.target != null && shot.target.IsAlive && shot.target.SpawnVersion == shot.targetVersion)
                shot.destination = shot.target.transform.position;
            else
                shot.target = null;

            shot.elapsed += Time.deltaTime;
            shot.visual.transform.position = Vector3.Lerp(shot.origin, shot.destination, shot.elapsed / shot.duration);
            if (shot.elapsed >= shot.duration)
            {
                ResolveImpact(shot.target, shot.destination, shot.kind, shot.damage);
                shot.target = null;
                shot.visual.SetActive(false);
            }
            flights[i] = shot;
        }
    }

    public static void ResolveImpact(EnemyMover target, Vector3 point, TowerAttack.TowerKind kind, int damage)
    {
        if (kind == TowerAttack.TowerKind.Mage)
        {
            var enemies = EnemyMover.Active;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                EnemyMover enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive) continue;
                Vector2 offset = (Vector2)enemy.transform.position - (Vector2)point;
                if (offset.sqrMagnitude <= 1f) enemy.TakeDamage(damage);
            }
            return;
        }

        if (target == null || !target.IsAlive) return;
        if (kind == TowerAttack.TowerKind.Freezer) target.ApplySlow(1.4f);
        target.TakeDamage(damage);
    }
}