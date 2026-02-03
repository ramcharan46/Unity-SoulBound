using UnityEngine;
using System.Collections.Generic; // Required for Lists

/// <summary>
/// Manages the spawning of ShadeWisps to ensure a specific
/// number are active in the scene at any time.
/// </summary>
public class WispSpawner : MonoBehaviour
{
    [Header("Wisp Settings")]
    [Tooltip("The ShadeWisp prefab to be spawned.")]
    public GameObject wispPrefab;
    [Tooltip("The maximum number of wisps allowed to be active.")]
    public int maxWisps = 5;

    [Header("Spawner Settings")]
    [Tooltip("A list of all possible points where wisps can spawn.")]
    public Transform[] spawnPoints;
    [Tooltip("How often (in seconds) the spawner checks if it needs to spawn more.")]
    public float spawnCheckInterval = 2.0f;

    // --- Private State ---
    private List<ShadeWisp> currentWisps = new List<ShadeWisp>();
    private float spawnTimer;

    void Start()
    {
        if (wispPrefab == null)
            Debug.LogError("WispSpawner: Wisp Prefab not assigned!");
        
        if (spawnPoints.Length == 0)
            Debug.LogError("WispSpawner: No spawn points assigned!");

        spawnTimer = spawnCheckInterval;
    }

    void Update()
    {
        // Timer to check if we need to spawn
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = spawnCheckInterval;
            TrySpawnWisp();
        }
    }

    /// <summary>
    /// Checks if more wisps are needed and spawns one if so.
    /// </summary>
    private void TrySpawnWisp()
    {
        // 1. Clean the list of any wisps that were destroyed (e.g., killed by player)
        // We iterate backwards to safely remove items from a list
        for (int i = currentWisps.Count - 1; i >= 0; i--)
        {
            if (currentWisps[i] == null)
            {
                currentWisps.RemoveAt(i);
            }
        }

        // 2. Check if we are below the max count
        if (currentWisps.Count < maxWisps)
        {
            // 3. If so, spawn a new one
            SpawnWisp();
        }
    }

    /// <summary>
    /// Instantiates a new wisp at a random spawn point.
    /// </summary>
    private void SpawnWisp()
    {
        if (spawnPoints.Length == 0) return; // Safety check

        // Pick a random spawn point
        Transform randomSpawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

        // Instantiate the prefab
        GameObject newWispGO = Instantiate(wispPrefab, randomSpawnPoint.position, Quaternion.identity);

        // Get the ShadeWisp component and add it to our tracking list
        ShadeWisp newWisp = newWispGO.GetComponent<ShadeWisp>();
        if (newWisp != null)
        {
            currentWisps.Add(newWisp);
        }
        else
        {
            // This should not happen if your prefab is set up correctly
            Debug.LogError("WispSpawner: Spawned prefab is missing a ShadeWisp component!");
            Destroy(newWispGO);
        }
    }
}