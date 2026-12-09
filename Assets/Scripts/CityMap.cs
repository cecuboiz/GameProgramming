using System.Collections.Generic;
using UnityEngine;

// What the city looks like to the monsters and the traffic (#29).
// - A grid of 1 m cells: which cells are free (not inside a building, tree, lamp...).
// - A flow field: a few times per second every free cell learns how far it is from the
//   hero, walking around buildings. Monsters step to the neighbor cell that is closer,
//   so they come at you through the streets and alleys instead of getting stuck on walls.
// - Spawn points around the hero, and the cars driving around the road grid.
// - Hides the guns in back alleys and parks (#30).
public class CityMap : MonoBehaviour
{
    public static CityMap Instance { get; private set; }

    [Header("Grid")]
    public float halfSize = 88f;       // same as the Stage
    public float cellSize = 1f;
    public float flowInterval = 0.2f;  // seconds between flow field updates
    public int flowRange = 80;         // cells; monsters further away just walk straight at the hero

    [Header("Roads (set by the city builder)")]
    public float roadPitch = 28f;      // distance between two parallel roads
    public float roadHalf = 84f;       // the outermost roads are at +-roadHalf
    public float laneOffset = 2f;      // cars drive this far right of the road center

    [Header("Traffic")]
    public GameObject[] carPrefabs;
    public int trafficCars = 8;
    public float trafficMinDistance = 30f;   // not right next to the hero

    [Header("Hidden guns (#30)")]
    public Vector3[] hiddenSpots;            // back alleys and parks (from the city builder)
    public WeaponRoster weapons;
    public Material beamMaterial;
    public float gunMinDistance = 30f;       // from the start
    public float gunSpacing = 40f;           // between two guns

    int size;              // cells per side
    float origin;          // world x / z of cell 0
    bool[] free;
    int[] distance;        // flow field: steps to the hero, -1 = unknown / too far
    int[] queue;
    float nextFlow;
    bool flowReady;

    static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] StepZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        BuildGrid();
        SpawnTraffic();
        HideGuns();
    }

    // ------------------------------------------------------------------ hidden guns (#30)

    // Every gun except the starting pistol goes to a random hidden spot, a new place every run:
    // away from the start and away from each other.
    void HideGuns()
    {
        if (hiddenSpots == null || hiddenSpots.Length == 0) return;
        var spots = new List<Vector3>(hiddenSpots);
        for (int i = 0; i < spots.Count; i++)
        {
            int j = Random.Range(i, spots.Count);
            Vector3 tmp = spots[i]; spots[i] = spots[j]; spots[j] = tmp;
        }

        PlayerController player = PlayerController.Instance;
        Vector3 start = player != null ? player.transform.position : Vector3.zero;
        var used = new List<Vector3>();
        for (int gun = 1; gun < Upgrades.WeaponSlots; gun++)
        {
            int pick = -1;
            for (int pass = 0; pass < 2 && pick < 0; pass++)   // 2nd pass: may be closer together
                for (int i = 0; i < spots.Count && pick < 0; i++)
                {
                    Vector3 s = spots[i];
                    if (!IsFree(s) || Flat(s - start) < gunMinDistance) continue;
                    bool crowded = false;
                    foreach (Vector3 u in used) if (Flat(s - u) < gunSpacing) crowded = true;
                    if (pass == 0 && crowded) continue;
                    pick = i;
                }
            if (pick < 0) break;
            used.Add(spots[pick]);
            WeaponPickup.Create(weapons, gun, spots[pick], beamMaterial);
            spots.RemoveAt(pick);
        }
    }

    static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

    void Update()
    {
        if (Time.time < nextFlow) return;
        nextFlow = Time.time + flowInterval;
        PlayerController player = PlayerController.Instance;
        if (player != null) UpdateFlow(player.CameraFocus);
    }

    // ------------------------------------------------------------------ grid

    void BuildGrid()
    {
        size = Mathf.CeilToInt(halfSize * 2f / cellSize);
        origin = -halfSize;
        free = new bool[size * size];
        distance = new int[size * size];
        queue = new int[size * size];
        for (int i = 0; i < free.Length; i++) free[i] = true;

        // Every solid, non-moving collider blocks the cells under it (+ a monster's radius).
        foreach (Collider c in FindObjectsByType<Collider>())
        {
            if (!c.enabled || c.isTrigger || c.attachedRigidbody != null) continue;
            if (c.GetComponentInParent<Car>() != null) continue;   // cars move: not part of the map
            if (c.GetComponentInParent<PlayerController>() != null || c.GetComponentInParent<Monster>() != null) continue;
            Bounds b = c.bounds;
            if (b.max.y < 0.2f) continue;                          // flat ground
            int x0 = CellX(b.min.x - 0.45f), x1 = CellX(b.max.x + 0.45f);
            int z0 = CellX(b.min.z - 0.45f), z1 = CellX(b.max.z + 0.45f);
            for (int z = Mathf.Max(0, z0); z <= Mathf.Min(size - 1, z1); z++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(size - 1, x1); x++)
                    free[z * size + x] = false;
        }
        Array_Fill(distance, -1);
    }

    static void Array_Fill(int[] array, int value)
    {
        for (int i = 0; i < array.Length; i++) array[i] = value;
    }

    int CellX(float world) { return Mathf.FloorToInt((world - origin) / cellSize); }

    int CellOf(Vector3 p)
    {
        int x = CellX(p.x), z = CellX(p.z);
        if (x < 0 || z < 0 || x >= size || z >= size) return -1;
        return z * size + x;
    }

    Vector3 CellCenter(int cell)
    {
        int x = cell % size, z = cell / size;
        return new Vector3(origin + (x + 0.5f) * cellSize, 0.5f, origin + (z + 0.5f) * cellSize);
    }

    public bool IsFree(Vector3 p)
    {
        if (free == null) return true;
        int c = CellOf(p);
        return c >= 0 && free[c];
    }

    // ------------------------------------------------------------------ flow field

    void UpdateFlow(Vector3 target)
    {
        if (free == null) return;
        int start = CellOf(target);
        if (start < 0) return;
        if (!free[start]) start = NearestFree(start);
        if (start < 0) return;

        Array_Fill(distance, -1);
        int head = 0, tail = 0;
        distance[start] = 0;
        queue[tail++] = start;
        while (head < tail)
        {
            int cell = queue[head++];
            int d = distance[cell];
            if (d >= flowRange) continue;
            int cx = cell % size, cz = cell / size;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + StepX[k], nz = cz + StepZ[k];
                if (nx < 0 || nz < 0 || nx >= size || nz >= size) continue;
                int next = nz * size + nx;
                if (!free[next] || distance[next] >= 0) continue;
                // No cutting corners diagonally past a wall.
                if (k >= 4 && (!free[cz * size + nx] || !free[nz * size + cx])) continue;
                distance[next] = d + 1;
                queue[tail++] = next;
            }
        }
        flowReady = true;
    }

    int NearestFree(int cell)
    {
        int cx = cell % size, cz = cell / size;
        for (int r = 1; r < 6; r++)
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= size || z >= size) continue;
                    if (free[z * size + x]) return z * size + x;
                }
        return -1;
    }

    // Which way a monster at 'from' should walk to reach the hero. False = walk straight at the hero.
    public bool TryGetDirection(Vector3 from, out Vector3 direction)
    {
        direction = Vector3.zero;
        if (!flowReady) return false;
        int cell = CellOf(from);
        if (cell < 0) return false;
        int here = distance[cell];
        if (here == 0) return false;

        int cx = cell % size, cz = cell / size;
        int best = -1;
        int bestDistance = here >= 0 ? here : int.MaxValue;
        for (int k = 0; k < 8; k++)
        {
            int nx = cx + StepX[k], nz = cz + StepZ[k];
            if (nx < 0 || nz < 0 || nx >= size || nz >= size) continue;
            int next = nz * size + nx;
            int d = distance[next];
            if (d >= 0 && d < bestDistance) { bestDistance = d; best = next; }
        }
        if (best < 0) return false;

        direction = CellCenter(best) - from;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return false;
        direction.Normalize();
        return true;
    }

    // ------------------------------------------------------------------ spawning

    // A free spot between minRadius and maxRadius from 'around' that the camera can't see
    // and that has a way to the hero.
    // Most waves come from where the camera looks, far away in the mist, so you see them coming
    // (the camera is behind the hero). The rest come from any side: the red edge arrows show those.
    [Header("Spawning")]
    public float frontSpawnShare = 0.7f;
    public float frontSpawnAngle = 60f;   // degrees left / right of the camera direction

    public bool TryFindSpawnPoint(Vector3 around, float minRadius, float maxRadius, out Vector3 point)
    {
        bool front = Stage.Instance != null && Random.value < frontSpawnShare;
        Vector3 forward = Stage.Instance != null ? Stage.Instance.FlatForward : Vector3.forward;
        float minDot = Mathf.Cos(frontSpawnAngle * Mathf.Deg2Rad);

        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < 40; i++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(minRadius, maxRadius);
                Vector3 p = new Vector3(around.x + r.x, 0.5f, around.z + r.y);
                int c = CellOf(p);
                if (c < 0 || !free[c]) continue;
                if (flowReady && distance[c] < 0) continue;                 // walled in / too far by road
                if (Mathf.Abs(p.x) > halfSize - 1f || Mathf.Abs(p.z) > halfSize - 1f) continue;
                if (pass == 0 && front && Vector3.Dot(new Vector3(r.x, 0f, r.y).normalized, forward) < minDot)
                    continue;                                               // first try: in front
                point = CellCenter(c);
                return true;
            }
        point = around;
        return false;
    }

    // A free spot close to 'center' (for monsters of one wave standing together).
    public Vector3 FreeSpotNear(Vector3 center, float radius)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector2 r = Random.insideUnitCircle * radius;
            Vector3 p = new Vector3(center.x + r.x, 0.5f, center.z + r.y);
            if (IsFree(p)) return p;
        }
        return center;
    }

    // ------------------------------------------------------------------ traffic

    void SpawnTraffic()
    {
        if (carPrefabs == null || carPrefabs.Length == 0) return;
        PlayerController player = PlayerController.Instance;
        Vector3 hero = player != null ? player.transform.position : Vector3.zero;

        int roads = Mathf.RoundToInt(roadHalf * 2f / roadPitch) + 1;
        var used = new HashSet<int>();
        for (int n = 0, tries = 0; n < trafficCars && tries < 200; tries++)
        {
            int ix = Random.Range(0, roads), iz = Random.Range(0, roads);
            if (!used.Add(ix * 100 + iz)) continue;
            Vector3 corner = new Vector3(-roadHalf + ix * roadPitch, 0f, -roadHalf + iz * roadPitch);
            if (Vector3.Distance(corner, hero) < trafficMinDistance) continue;

            Vector3 dir = RandomRoadDirection(corner, Vector3.zero);
            if (dir == Vector3.zero) continue;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 pos = corner + right * laneOffset + dir * 6f;

            GameObject prefab = carPrefabs[Random.Range(0, carPrefabs.Length)];
            if (prefab == null) continue;
            GameObject go = Instantiate(prefab, pos, Quaternion.LookRotation(dir));
            go.name = prefab.name + " (traffic)";
            go.GetComponent<Car>().StartTraffic(dir, corner + dir * roadPitch);
            n++;
        }
    }

    // A direction to leave the intersection at 'corner' (not back where we came from,
    // not off the edge of the road grid). Straight ahead is twice as likely.
    public Vector3 RandomRoadDirection(Vector3 corner, Vector3 cameFrom)
    {
        var options = new List<Vector3>();
        foreach (Vector3 d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            if (cameFrom != Vector3.zero && Vector3.Dot(d, cameFrom) < -0.5f) continue;   // no U-turn
            Vector3 next = corner + d * roadPitch;
            if (Mathf.Abs(next.x) > roadHalf + 0.1f || Mathf.Abs(next.z) > roadHalf + 0.1f) continue;
            options.Add(d);
            if (cameFrom != Vector3.zero && Vector3.Dot(d, cameFrom) > 0.5f) options.Add(d);
        }
        if (options.Count == 0) return cameFrom == Vector3.zero ? Vector3.zero : -cameFrom;
        return options[Random.Range(0, options.Count)];
    }
}
