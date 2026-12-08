using System.Collections.Generic;
using UnityEngine;

// Endless forward track: the view scrolls forward (+Z) all the time.
// Ground tiles and side walls are recycled: tiles that fall behind the camera move to the front.
public class Stage : MonoBehaviour
{
    public static Stage Instance { get; private set; }

    [Header("Track")]
    public float halfWidth = 6f;
    public float scrollSpeed = 2.5f;      // meters per second
    public float tileLength = 10f;
    public int tileCount = 8;             // keep it even so colors keep alternating
    public float wallHeight = 1.2f;
    public Material groundMaterialA;
    public Material groundMaterialB;
    public Material wallMaterial;

    [Header("Camera")]
    public Camera followCamera;
    public Vector3 cameraOffset = new Vector3(0, 11f, -8f);
    public float cameraPitch = 55f;

    [Header("Camera shake")]
    public float shakeMaxOffset = 0.45f;  // meters at full trauma
    public float shakeMaxAngle = 2.5f;    // degrees of roll at full trauma
    public float shakeFrequency = 22f;
    public float traumaDecay = 1.6f;      // per second

    public float ScrollZ { get; private set; }
    float trauma;                          // 0..1, shake strength = trauma squared
    public bool Scrolling { get; set; } = true;

    readonly Queue<Transform> tiles = new Queue<Transform>();
    float nextTileZ;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        nextTileZ = -2 * tileLength;
        for (int i = 0; i < tileCount; i++)
        {
            Transform tile = CreateTile(i);
            PlaceTile(tile);
            tiles.Enqueue(tile);
        }
        if (followCamera == null) followCamera = Camera.main;
        UpdateCamera();
    }

    void Update()
    {
        if (Scrolling) ScrollZ += scrollSpeed * Time.deltaTime;

        // Recycle the oldest tile once it is well behind the camera.
        Transform oldest = tiles.Peek();
        if (oldest.position.z + tileLength < ScrollZ - 15f)
        {
            tiles.Dequeue();
            PlaceTile(oldest);
            tiles.Enqueue(oldest);
        }
    }

    void LateUpdate()
    {
        UpdateCamera();
    }

    void UpdateCamera()
    {
        if (followCamera == null) return;

        // Smooth random shake (Perlin noise), strongest right after a big hit.
        trauma = Mathf.Max(0f, trauma - traumaDecay * Time.unscaledDeltaTime);
        float shake = trauma * trauma;
        float t = Time.unscaledTime * shakeFrequency;
        Vector3 offset = new Vector3(
            (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f),
            (Mathf.PerlinNoise(0.2f, t) * 2f - 1f),
            0f) * shakeMaxOffset * shake;
        float roll = (Mathf.PerlinNoise(t, t * 0.5f) * 2f - 1f) * shakeMaxAngle * shake;

        followCamera.transform.position = new Vector3(cameraOffset.x, cameraOffset.y, ScrollZ + cameraOffset.z) + offset;
        followCamera.transform.rotation = Quaternion.Euler(cameraPitch, 0, roll);
    }

    // Adds shake: 0.1 = small bump, 0.3 = big hit, 0.7 = game over.
    public static void Shake(float amount)
    {
        if (Instance != null) Instance.trauma = Mathf.Min(1f, Instance.trauma + amount);
    }

    void PlaceTile(Transform tile)
    {
        tile.position = new Vector3(0, 0, nextTileZ);
        nextTileZ += tileLength;
    }

    // One track piece: ground slab + left and right wall.
    Transform CreateTile(int index)
    {
        var root = new GameObject("Track Tile " + index).transform;
        root.SetParent(transform);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.SetParent(root);
        ground.transform.localPosition = new Vector3(0, -0.1f, tileLength / 2f);
        ground.transform.localScale = new Vector3(halfWidth * 2f, 0.2f, tileLength);
        ground.GetComponent<Renderer>().sharedMaterial = index % 2 == 0 ? groundMaterialA : groundMaterialB;
        Destroy(ground.GetComponent<Collider>());

        for (int side = -1; side <= 1; side += 2)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = side < 0 ? "Wall Left" : "Wall Right";
            wall.transform.SetParent(root);
            wall.transform.localPosition = new Vector3(side * (halfWidth + 0.25f), wallHeight / 2f, tileLength / 2f);
            wall.transform.localScale = new Vector3(0.5f, wallHeight, tileLength);
            wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
            Destroy(wall.GetComponent<Collider>());
        }
        return root;
    }

    // Keeps something of the given radius between the side walls.
    public float ClampX(float x, float radius)
    {
        float limit = halfWidth - radius;
        return Mathf.Clamp(x, -limit, limit);
    }
}
