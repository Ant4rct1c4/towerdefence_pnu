using UnityEngine;

public class BaseHealth : MonoBehaviour
{
    public static BaseHealth Instance { get; private set; }
    [SerializeField] private int startingHealth = 20;
    public int Health { get; private set; }

    private void Awake()
    {
        Instance = this;
        Health = startingHealth;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void TakeHit()
    {
        Health = Mathf.Max(0, Health - 1);
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(12, 12, 130, 28), "Base HP: " + Health);
    }
}