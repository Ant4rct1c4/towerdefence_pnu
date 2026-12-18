using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TowerPlacement : MonoBehaviour
{
    [SerializeField] private Tilemap ground;
    [SerializeField] private TileBase grassTile;
    [SerializeField] private TowerAttack archerPrefab;
    [SerializeField] private TowerAttack magePrefab;
    [SerializeField] private TowerAttack freezerPrefab;
    [SerializeField] private TowerAttack cannonPrefab;
    [SerializeField] private Camera boardCamera;
    [SerializeField] private int startingGold = 300;

    private static readonly string[] names = { "Archer", "Mage", "Freezer", "Cannon" };
    private static readonly int[] costs = { 100, 150, 120, 200 };
    private readonly HashSet<Vector3Int> occupied = new HashSet<Vector3Int>();
    private TowerAttack[] prefabs;
    private int gold;
    private int selected;

    private void Start()
    {
        gold = startingGold;
        prefabs = new[] { archerPrefab, magePrefab, freezerPrefab, cannonPrefab };
        if (boardCamera == null) boardCamera = Camera.main;
        if (ground == null || grassTile == null || archerPrefab == null || boardCamera == null)
        {
            Debug.LogError("Assign Ground, Grass Tile, Archer Prefab and Camera.", this);
            enabled = false;
        }
    }

    public void AddGold(int amount) { gold += amount; }

    public bool PlaceStressTowers(int count)
    {
        if (ground == null || grassTile == null || prefabs == null) return false;
        foreach (TowerAttack prefab in prefabs)
            if (prefab == null) return false;

        var nearRoad = new List<Vector3Int>();
        var other = new List<Vector3Int>();
        foreach (Vector3Int cell in ground.cellBounds.allPositionsWithin)
        {
            if (ground.GetTile(cell) != grassTile || occupied.Contains(cell)) continue;
            if (IsRoad(cell + Vector3Int.left) || IsRoad(cell + Vector3Int.right) ||
                IsRoad(cell + Vector3Int.up) || IsRoad(cell + Vector3Int.down))
                nearRoad.Add(cell);
            else other.Add(cell);
        }

        nearRoad.AddRange(other);
        if (nearRoad.Count < count) return false;
        for (int i = 0; i < count; i++) Place(nearRoad[i], prefabs[i % prefabs.Length]);
        return true;
    }

    private bool IsRoad(Vector3Int cell)
    {
        TileBase tile = ground.GetTile(cell);
        return tile != null && tile != grassTile;
    }

    private void Place(Vector3Int cell, TowerAttack prefab)
    {
        Instantiate(prefab, ground.GetCellCenterWorld(cell), Quaternion.identity);
        occupied.Add(cell);
    }

    private void Update()
    {
        if (!WaveSpawner.CanBuild) return;
        Vector2 mouse;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        mouse = Mouse.current.position.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (!Input.GetMouseButtonDown(0)) return;
        mouse = Input.mousePosition;
#else
        return;
#endif
        if (mouse.x < 154f && mouse.y > Screen.height - 214f) return;
        if (mouse.x > Screen.width - 230f && mouse.y > Screen.height - 120f) return;
        if (prefabs[selected] == null || gold < costs[selected]) return;

        Ray ray = boardCamera.ScreenPointToRay(mouse);
        Plane plane = new Plane(ground.transform.forward, ground.transform.position);
        if (!plane.Raycast(ray, out float distance)) return;
        Vector3Int cell = ground.WorldToCell(ray.GetPoint(distance));
        if (ground.GetTile(cell) != grassTile || occupied.Contains(cell)) return;

        Place(cell, prefabs[selected]);
        gold -= costs[selected];
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(12, 44, 130, 28), "Gold: " + gold);
        if (!WaveSpawner.CanBuild || prefabs == null) return;
        for (int i = 0; i < names.Length; i++)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && prefabs[i] != null;
            string label = (i == selected ? "> " : "") + names[i] + " - " + costs[i];
            if (GUI.Button(new Rect(12, 79 + i * 33, 130, 29), label)) selected = i;
            GUI.enabled = wasEnabled;
        }
    }
}