using UnityEngine;

// Square arena with 4 walls. Nothing (player, enemy, balls) can leave it.
// The walls are built automatically when Play starts.
public static class Arena
{
    public const float HalfSize = 10f;     // ground plane is 20x20
    const float WallThickness = 0.5f;
    const float WallHeight = 1.5f;
    static readonly Color WallColor = new Color(0.25f, 0.3f, 0.4f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BuildWalls()
    {
        var root = new GameObject("Arena Walls");
        float offset = HalfSize + WallThickness / 2f;
        float length = HalfSize * 2f + WallThickness * 2f;

        CreateWall(root.transform, "Wall North", new Vector3(0, WallHeight / 2f, offset), new Vector3(length, WallHeight, WallThickness));
        CreateWall(root.transform, "Wall South", new Vector3(0, WallHeight / 2f, -offset), new Vector3(length, WallHeight, WallThickness));
        CreateWall(root.transform, "Wall East", new Vector3(offset, WallHeight / 2f, 0), new Vector3(WallThickness, WallHeight, length));
        CreateWall(root.transform, "Wall West", new Vector3(-offset, WallHeight / 2f, 0), new Vector3(WallThickness, WallHeight, length));
    }

    static void CreateWall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent);
        wall.transform.position = position;
        wall.transform.localScale = size;
        wall.GetComponent<Renderer>().material.color = WallColor;
    }

    // Keeps an object of the given half-width inside the walls.
    public static Vector3 Clamp(Vector3 position, float radius)
    {
        float limit = HalfSize - radius;
        position.x = Mathf.Clamp(position.x, -limit, limit);
        position.z = Mathf.Clamp(position.z, -limit, limit);
        return position;
    }
}
