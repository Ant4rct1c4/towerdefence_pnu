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
    [SerializeField] private Camera boardCamera;
    [SerializeField] private int startingGold = 300;
    private const int ArcherCost = 100;
    private readonly HashSet<Vector3Int> occupied = new HashSet<Vector3Int>();
    private int gold;

    private void Start()
    {
        gold = startingGold;
        if (boardCamera == null) boardCamera = Camera.main;
        if (ground == null || grassTile == null || archerPrefab == null || boardCamera == null)
        {
            Debug.LogError("Assign Ground, Grass Tile, Archer Prefab and Camera.", this);
            enabled = false;
        }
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
        if (mouse.x < 142f && mouse.y > Screen.height - 74f) return;
        if (mouse.x > Screen.width - 230f && mouse.y > Screen.height - 84f) return;
        if (gold < ArcherCost) return;

        Ray ray = boardCamera.ScreenPointToRay(mouse);
        Plane plane = new Plane(ground.transform.forward, ground.transform.position);
        if (!plane.Raycast(ray, out float distance)) return;
        Vector3Int cell = ground.WorldToCell(ray.GetPoint(distance));
        if (ground.GetTile(cell) != grassTile || occupied.Contains(cell)) return;

        Instantiate(archerPrefab, ground.GetCellCenterWorld(cell), Quaternion.identity);
        occupied.Add(cell);
        gold -= ArcherCost;
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(12, 44, 130, 28), "Gold: " + gold);
    }
}