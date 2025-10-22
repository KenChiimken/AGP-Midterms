using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class MazeGenerator : MonoBehaviour
{
    [Header("Wall Prefabs")]
    public GameObject largeWallPrefab;
    public int largeWallCount = 3;

    public GameObject mediumWallPrefab;
    public int mediumWallCount = 6;

    public GameObject smallWallPrefab;
    public int smallWallCount = 10;

    [Header("Spawn Area (where walls may appear)")]
    public Vector3 spawnAreaSize = new Vector3(200f, 0f, 200f);
    public Vector3 spawnAreaCenter = Vector3.zero;

    [Header("Start and Finish References")]
    public Transform startPoint;
    public Transform finishPoint;

    [Header("Checks & Rules")]
    public LayerMask groundLayer = 1 << 0;
    public string wallTag = "MazeWall";
    public string startTag = "StartLine";
    public string finishTag = "FinishLine";
    public bool allowWallOverlap = true;
    public int maxAttemptsPerWall = 150;

    private GameObject startObj;
    private GameObject finishObj;
    private List<GameObject> spawnedWalls = new List<GameObject>();

    [Header("Clearance Settings")]
    public float clearanceRadius = 3f; // Minimum distance around start/finish where walls cannot spawn

    void Start()
    {
        SetupStartFinish();

        SpawnWalls(largeWallPrefab, largeWallCount);
        SpawnWalls(mediumWallPrefab, mediumWallCount);
        SpawnWalls(smallWallPrefab, smallWallCount);

        Debug.Log($"Spawned {spawnedWalls.Count} walls. Start at {startObj.transform.position}, Finish at {finishObj.transform.position}");
    }

    void SetupStartFinish()
    {
        if (startPoint == null || finishPoint == null)
        {
            Debug.LogError("StartPoint or FinishPoint is not assigned! Please assign empty GameObjects in the Inspector.");
            return;
        }

        startObj = new GameObject("StartLine");
        startObj.transform.position = startPoint.position;
        startObj.tag = startTag;

        finishObj = new GameObject("FinishLine");
        finishObj.transform.position = finishPoint.position;
        finishObj.tag = finishTag;
    }

    void SpawnWalls(GameObject wallPrefab, int count)
    {
        if (wallPrefab == null)
        {
            Debug.LogWarning("No wall prefab assigned.");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            bool placed = false;
            for (int attempt = 0; attempt < maxAttemptsPerWall; attempt++)
            {
                Vector3 candidate = RandomPointInSpawnArea();
                Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                Ray ray = new Ray(candidate + Vector3.up * 5f, Vector3.down);
                if (!Physics.Raycast(ray, out RaycastHit hit, 10f, groundLayer))
                    continue;

                // Check if candidate is within clearanceRadius of Start or Finish
                float distanceToStart = Vector3.Distance(candidate, startObj.transform.position);
                float distanceToFinish = Vector3.Distance(candidate, finishObj.transform.position);
                if (distanceToStart < clearanceRadius || distanceToFinish < clearanceRadius)
                    continue;

                Collider[] overlaps = Physics.OverlapBox(candidate, wallPrefab.transform.localScale / 2f * 0.99f);

                bool touchesWall = false;
                foreach (var c in overlaps)
                {
                    if (c.CompareTag(wallTag))
                        touchesWall = true;
                }

                if (!allowWallOverlap && touchesWall)
                    continue;

                GameObject wall = Instantiate(wallPrefab, candidate, rot);
                wall.tag = wallTag;
                spawnedWalls.Add(wall);
                placed = true;
                break;
            }
            if (!placed)
                Debug.LogWarning($"Could not place a wall after {maxAttemptsPerWall} attempts.");
        }
    }

    Vector3 RandomPointInSpawnArea()
    {
        float x = Random.Range(spawnAreaCenter.x - spawnAreaSize.x / 2f, spawnAreaCenter.x + spawnAreaSize.x / 2f);
        float z = Random.Range(spawnAreaCenter.z - spawnAreaSize.z / 2f, spawnAreaCenter.z + spawnAreaSize.z / 2f);
        return new Vector3(x, 0f, z);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(spawnAreaCenter, new Vector3(spawnAreaSize.x, 1f, spawnAreaSize.z));

        if (startPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(startPoint.position, clearanceRadius);
        }

        if (finishPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(finishPoint.position, clearanceRadius);
        }
    }
}
