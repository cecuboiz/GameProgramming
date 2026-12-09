using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Editor (#29): builds the city into the game scene. Called by CoinDodgeSetup.
//   - buildings: City Voxel Pack (Asset Store), scaled to our hero size
//   - cars: Free low poly car pack by Nebula (Asset Store)
//   - roads, sidewalks, road markings, parks, parking lots, lamps, edge barriers: our own
// Both packs use the old built-in "Standard" shader (pink in URP), so their materials
// are switched to URP Lit first. The layout is random but always the same (fixed seed).
public static class CityBuilder
{
    // Asset Store packs (imported by hand, not in git)
    public const string CityPack = "Assets/CityVoxelPack/";
    public const string CarPack = "Assets/Nebula - Free low poly car pack/";
    const string BuildingDir = CityPack + "Assets/buildings/medium/Prefabs/";
    const string CarDir = CarPack + "Prefabs/Simple Vehicles/";
    const string CarColorDir = CarPack + "Materials/Saturated";
    static readonly string[] CarNames = { "Muscle", "Police", "Minivan", "Ambulance" };

    // Our own generated assets
    const string MaterialDir = "Assets/Materials/City";
    const string PrefabDir = "Assets/Prefabs/City";
    const string TextureDir = "Assets/Art/City";
    const string MarkingsPath = "Assets/Data/RoadMarkings.asset";

    // Layout in meters. Roads cross every Pitch meters; the hero starts on the middle crossing (0, 0).
    public const int Blocks = 6;                                // 6 x 6 blocks inside the city
    public const float BlockSize = 20f;                         // one block incl. its sidewalk
    public const float RoadWidth = 8f;
    public const float Pitch = BlockSize + RoadWidth;           // 28
    public const float Sidewalk = 2f;
    public const float LaneOffset = 2f;                         // cars drive 2 m right of the road center
    public const float RoadHalf = Blocks * Pitch / 2f;          // 84: the outermost roads
    public const float HalfSize = RoadHalf + RoadWidth / 2f;    // 88: the city edge
    const float BuildingScale = 0.25f;                          // voxel pack units -> meters
    const float CurbHeight = 0.1f;
    const float MaxRowDepth = 6f;                               // leaves a back alley of 4 m or more
    const int Seed = 2029;

    public class Result
    {
        public GameObject[] carPrefabs;
        public Vector3[] hiddenSpots;   // back alleys and parks: where the guns can be hidden (#30)
        public Material beamMaterial;   // see-through light beam over a hidden gun (#30)
    }

    static List<Vector3> hiddenSpots;

    enum BlockKind { Buildings, Park, Parking, Decor }

    class BuildingInfo
    {
        public GameObject prefab;
        public Bounds bounds;      // unscaled, relative to the prefab root
        public float width, depth; // meters
    }

    class Mats
    {
        public Material asphalt, lot, sidewalk, grass, marking, barrier, pole, glow, trunk, leaves;
        public Material pool;   // warm light circle on the ground under a street lamp (night)
    }

    static System.Random rng;
    static System.Random flickerRng;

    public static bool PacksPresent(out string missing)
    {
        missing = null;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BuildingDir + "building1.prefab") == null)
            missing = BuildingDir + "building1.prefab  (City Voxel Pack)";
        else if (AssetDatabase.LoadAssetAtPath<GameObject>(CarDir + "Muscle.prefab") == null)
            missing = CarDir + "Muscle.prefab  (Free low poly car pack)";
        return missing == null;
    }

    // Builds the city into the open scene. Returns the car prefabs for the traffic.
    public static Result Build()
    {
        rng = new System.Random(Seed);
        flickerRng = new System.Random(Seed + 1);
        hiddenSpots = new List<Vector3>();
        EnsureFolder(MaterialDir);
        EnsureFolder(PrefabDir);
        EnsureFolder(TextureDir);

        ConvertToUrp(CityPack);
        ConvertToUrp(CarPack);
        Mats mats = BuildMaterials();
        GameObject[] cars = BuildCarPrefabs(CarColors());
        List<BuildingInfo> catalog = LoadBuildings();
        AssetDatabase.SaveAssets();

        var city = new GameObject("City").transform;

        // Asphalt everywhere; blocks (sidewalks) sit on top of it.
        float groundSize = (HalfSize + BlockSize + 30f) * 2f;
        Slab("Asphalt", city, new Vector3(0f, -0.1f, 0f), new Vector3(groundSize, 0.2f, groundSize), mats.asphalt);

        var markings = new MarkingMesh();
        AddRoadMarkings(markings);

        // Which inner blocks are parks or parking lots.
        var kinds = new BlockKind[Blocks, Blocks];
        PickSpecial(kinds, BlockKind.Park, 4);
        PickSpecial(kinds, BlockKind.Parking, 3);

        var blocks = new GameObject("Blocks").transform;
        blocks.SetParent(city, false);
        for (int bx = -1; bx <= Blocks; bx++)
            for (int bz = -1; bz <= Blocks; bz++)
            {
                bool inside = bx >= 0 && bz >= 0 && bx < Blocks && bz < Blocks;
                BlockKind kind = inside ? kinds[bx, bz] : BlockKind.Decor;   // outer ring: the city goes on
                Vector3 center = new Vector3(BlockCenter(bx), 0f, BlockCenter(bz));
                BuildBlock(kind, center, blocks, catalog, mats, markings, cars);
            }

        var markGo = new GameObject("Road Markings", typeof(MeshFilter), typeof(MeshRenderer));
        markGo.transform.SetParent(city, false);
        markGo.GetComponent<MeshFilter>().sharedMesh = markings.Save(MarkingsPath);
        var markRenderer = markGo.GetComponent<MeshRenderer>();
        markRenderer.sharedMaterial = mats.marking;
        markRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SetStatic(markGo);

        BuildBarriers(city, mats.barrier);
        ParkCarsOnStreets(city, cars);
        return new Result { carPrefabs = cars, hiddenSpots = hiddenSpots.ToArray(), beamMaterial = BeamMaterial() };
    }

    // Unlit, see-through and additive (glows without lighting anything): the gun's beam and ring.
    static Material BeamMaterial()
    {
        string path = MaterialDir + "/City_GunBeam.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetFloat("_Surface", 1f);   // transparent
        mat.SetFloat("_Blend", 2f);     // additive
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);      // both sides
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.35f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static float BlockCenter(int index) { return -RoadHalf + RoadWidth / 2f + BlockSize / 2f + index * Pitch; }
    static float RoadLine(int index) { return -RoadHalf + index * Pitch; }

    static void PickSpecial(BlockKind[,] kinds, BlockKind kind, int count)
    {
        for (int placed = 0, guard = 0; placed < count && guard < 200; guard++)
        {
            int x = rng.Next(Blocks), z = rng.Next(Blocks);
            if (kinds[x, z] != BlockKind.Buildings) continue;
            if ((x == 2 || x == 3) && (z == 2 || z == 3)) continue;   // buildings around the start
            kinds[x, z] = kind;
            placed++;
        }
    }

    // ------------------------------------------------------------------ blocks

    static void BuildBlock(BlockKind kind, Vector3 center, Transform parent, List<BuildingInfo> catalog, Mats mats,
                           MarkingMesh markings, GameObject[] cars)
    {
        var block = new GameObject(kind + " Block").transform;
        block.SetParent(parent, false);
        block.position = center;

        Slab("Sidewalk", block, center + Vector3.up * (CurbHeight / 2f), new Vector3(BlockSize, CurbHeight, BlockSize), mats.sidewalk);
        float inner = BlockSize / 2f - Sidewalk;

        switch (kind)
        {
            case BlockKind.Buildings:
            case BlockKind.Decor:
                float northDepth = BuildRow(catalog, block, center, true, kind == BlockKind.Buildings);
                float southDepth = BuildRow(catalog, block, center, false, kind == BlockKind.Buildings);
                // The back alley between the two rows: a hiding place for a gun (#30).
                float alleyNorth = inner - northDepth, alleySouth = -inner + southDepth;
                if (kind == BlockKind.Buildings && alleyNorth - alleySouth >= 2.5f)
                    hiddenSpots.Add(center + new Vector3(Range(-5f, 5f), 0.5f, (alleyNorth + alleySouth) / 2f));
                break;

            case BlockKind.Park:
                Slab("Grass", block, center + Vector3.up * (CurbHeight + 0.01f), new Vector3(inner * 2f, 0.02f, inner * 2f), mats.grass);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = center + new Vector3(Range(-inner + 1.5f, inner - 1.5f), 0f, Range(-inner + 1.5f, inner - 1.5f));
                    Tree(block, p, mats);
                }
                hiddenSpots.Add(center + new Vector3(Range(-5f, 5f), 0.5f, Range(-5f, 5f)));   // among the trees (#30)
                break;

            case BlockKind.Parking:
                Slab("Lot", block, center + Vector3.up * (CurbHeight + 0.01f), new Vector3(inner * 2f, 0.02f, inner * 2f), mats.lot);
                for (int row = -1; row <= 1; row += 2)
                    for (int slot = 0; slot < 6; slot++)
                    {
                        float x = -inner + 1.4f + slot * 2.6f;
                        float z = row * (inner - 2.6f);
                        markings.Quad(center + new Vector3(x - 1.3f, 0f, z), new Vector2(0.12f, 4.6f), CurbHeight + 0.03f);
                        if (slot == 5) markings.Quad(center + new Vector3(x + 1.3f, 0f, z), new Vector2(0.12f, 4.6f), CurbHeight + 0.03f);
                        if (rng.NextDouble() < 0.4)
                            PlaceCar(cars, block, center + new Vector3(x, CurbHeight, z), row > 0 ? 180f : 0f);
                    }
                break;
        }

        if (kind != BlockKind.Decor)
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                    Lamp(block, center + new Vector3(cx * (BlockSize / 2f - 0.7f), CurbHeight, cz * (BlockSize / 2f - 0.7f)), mats);
    }

    // A row of buildings along the north (front faces +Z) or south (front faces -Z) street.
    // Sometimes a gap is left: a way from the street into the back alley.
    // Returns how deep the deepest building of the row is.
    static float BuildRow(List<BuildingInfo> catalog, Transform parent, Vector3 center, bool north, bool allowGap)
    {
        float inner = BlockSize / 2f - Sidewalk;
        float cursor = -inner;
        float deepest = 0f;
        bool gapDone = !allowGap;
        for (int guard = 0; guard < 20 && cursor < inner - 1.5f; guard++)
        {
            float remaining = inner - cursor;
            if (!gapDone && cursor > -inner + 3f && rng.NextDouble() < 0.45)
            {
                cursor += 2.8f;
                gapDone = true;
                continue;
            }
            var fits = catalog.FindAll(b => b.width <= remaining && b.depth <= MaxRowDepth);
            if (fits.Count == 0) break;
            BuildingInfo info = fits[rng.Next(fits.Count)];
            float x = cursor + info.width / 2f;
            float z = north ? inner - info.depth / 2f : -inner + info.depth / 2f;
            PlaceBuilding(info, parent, center + new Vector3(x, 0f, z), north ? 0f : 180f);
            deepest = Mathf.Max(deepest, info.depth);
            cursor += info.width + (float)rng.NextDouble() * 0.4f;
        }
        return deepest;
    }

    static void PlaceBuilding(BuildingInfo info, Transform parent, Vector3 worldCenter, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(info.prefab, parent);
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 offset = info.bounds.center * BuildingScale;
        offset.y = 0f;
        go.transform.localScale = Vector3.one * BuildingScale;
        go.transform.SetPositionAndRotation(new Vector3(worldCenter.x, CurbHeight, worldCenter.z) - rotation * offset, rotation);

        var box = go.AddComponent<BoxCollider>();
        box.center = info.bounds.center;
        box.size = info.bounds.size;
        go.AddComponent<Building>().renderers = go.GetComponentsInChildren<Renderer>();
        SetStatic(go);
    }

    static List<BuildingInfo> LoadBuildings()
    {
        var list = new List<BuildingInfo>();
        for (int n = 1; n <= 14; n++)
            foreach (string variant in new[] { "_Var1", "_Var2" })   // the variants have windows and doors
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BuildingDir + "building" + n + variant + ".prefab")
                          ?? AssetDatabase.LoadAssetAtPath<GameObject>(BuildingDir + "building" + n + ".prefab");
                if (prefab == null) continue;
                var temp = (GameObject)Object.Instantiate(prefab);
                temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                temp.transform.localScale = Vector3.one;
                Bounds b = RendererBounds(temp);
                Object.DestroyImmediate(temp);
                list.Add(new BuildingInfo
                {
                    prefab = prefab,
                    bounds = b,
                    width = b.size.x * BuildingScale,
                    depth = b.size.z * BuildingScale,
                });
            }
        return list;
    }

    // ------------------------------------------------------------------ props

    static void Tree(Transform parent, Vector3 p, Mats mats)
    {
        var tree = new GameObject("Tree").transform;
        tree.SetParent(parent, false);
        tree.position = p + Vector3.up * CurbHeight;
        float size = Range(0.85f, 1.25f);

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);   // keeps its collider: a solid trunk
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree, false);
        trunk.transform.localPosition = new Vector3(0f, 0.7f * size, 0f);
        trunk.transform.localScale = new Vector3(0.35f, 0.7f, 0.35f) * size;
        trunk.GetComponent<Renderer>().sharedMaterial = mats.trunk;

        for (int i = 0; i < 2; i++)
        {
            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Crown";
            Object.DestroyImmediate(crown.GetComponent<Collider>());
            crown.transform.SetParent(tree, false);
            crown.transform.localPosition = new Vector3(Range(-0.2f, 0.2f), (1.9f + i * 0.8f) * size, Range(-0.2f, 0.2f));
            crown.transform.localScale = Vector3.one * (2.2f - i * 0.7f) * size;
            crown.GetComponent<Renderer>().sharedMaterial = mats.leaves;
        }
        SetStatic(tree.gameObject);
    }

    static void Lamp(Transform parent, Vector3 p, Mats mats)
    {
        var lamp = new GameObject("Street Lamp").transform;
        lamp.SetParent(parent, false);
        lamp.position = p;

        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(lamp, false);
        pole.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        pole.transform.localScale = new Vector3(0.14f, 1.6f, 0.14f);
        pole.GetComponent<Renderer>().sharedMaterial = mats.pole;

        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Light";
        Object.DestroyImmediate(head.GetComponent<Collider>());
        head.transform.SetParent(lamp, false);
        head.transform.localPosition = new Vector3(0f, 3.25f, 0f);
        head.transform.localScale = new Vector3(0.45f, 0.18f, 0.45f);
        head.GetComponent<Renderer>().sharedMaterial = mats.glow;

        // Night: the circle of light on the ground under it.
        var pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pool.name = "Light Pool";
        Object.DestroyImmediate(pool.GetComponent<Collider>());
        pool.transform.SetParent(lamp, false);
        pool.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        pool.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        pool.transform.localScale = new Vector3(7f, 7f, 1f);
        var poolRenderer = pool.GetComponent<Renderer>();
        poolRenderer.sharedMaterial = mats.pool;
        poolRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        poolRenderer.receiveShadows = false;
        SetStatic(lamp.gameObject);

        // About one lamp in six is broken and flickers (horror night).
        if (flickerRng.NextDouble() < 0.17)   // own random: the city layout stays the same
        {
            var flicker = lamp.gameObject.AddComponent<LampFlicker>();
            flicker.lights = new[] { head.GetComponent<Renderer>(), poolRenderer };
        }
    }

    static void BuildBarriers(Transform city, Material material)
    {
        var root = new GameObject("City Edge").transform;
        root.SetParent(city, false);
        float edge = HalfSize - 0.25f;
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side < 2;
            float sign = side % 2 == 0 ? 1f : -1f;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Barrier";
            wall.transform.SetParent(root, false);
            wall.transform.position = alongX ? new Vector3(0f, 0.45f, sign * edge) : new Vector3(sign * edge, 0.45f, 0f);
            wall.transform.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
            wall.transform.localScale = new Vector3(HalfSize * 2f, 0.9f, 0.5f);
            wall.GetComponent<Renderer>().sharedMaterial = material;
            SetStatic(wall);
        }
    }

    // ------------------------------------------------------------------ cars

    static GameObject[] BuildCarPrefabs(Material[] colors)
    {
        var list = new List<GameObject>();
        foreach (string name in CarNames)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(CarDir + name + ".prefab");
            if (source == null) continue;

            var root = new GameObject("Car_" + name);
            var model = (GameObject)Object.Instantiate(source, root.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);

            Bounds b = RendererBounds(model);
            var box = root.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size;

            var car = root.AddComponent<Car>();
            car.bodyColors = name == "Muscle" || name == "Minivan" ? colors : null;   // police / ambulance keep their colors
            if (name == "Muscle") { car.maxSpeed = 19f; car.turboSpeed = 27f; }
            if (name == "Ambulance") { car.maxHp = 16; car.maxSpeed = 15f; }
            list.Add(SavePrefab(root, PrefabDir + "/Car_" + name + ".prefab"));
        }
        return list.ToArray();
    }

    static Material[] CarColors()
    {
        var list = new List<Material>();
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { CarColorDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetDirectoryName(path).Replace('\\', '/') != CarColorDir) continue;   // not the DualTone folder
            list.Add(AssetDatabase.LoadAssetAtPath<Material>(path));
        }
        return list.ToArray();
    }

    static void PlaceCar(GameObject[] cars, Transform parent, Vector3 position, float yaw)
    {
        if (cars.Length == 0) return;
        // Mostly everyday cars; police and ambulances are rarer.
        int pick = rng.NextDouble() < 0.75 ? (rng.NextDouble() < 0.5 ? 0 : Mathf.Min(2, cars.Length - 1)) : rng.Next(cars.Length);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(cars[pick], parent);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
    }

    // Parked cars along the curbs (right side of the road, facing the way traffic goes),
    // and one right next to the start so the hero can drive at once.
    static void ParkCarsOnStreets(Transform city, GameObject[] cars)
    {
        var root = new GameObject("Parked Cars").transform;
        root.SetParent(city, false);
        if (cars.Length == 0) return;
        PlaceCar(new[] { cars[0] }, root, new Vector3(LaneOffset + 1f, 0f, 9f), 0f);

        int roads = Blocks + 1;
        for (int road = 0; road < roads; road++)
            for (int seg = 0; seg < Blocks; seg++)
                for (int side = -1; side <= 1; side += 2)
                    for (int axis = 0; axis < 2; axis++)
                    {
                        if (rng.NextDouble() > 0.28) continue;
                        float line = RoadLine(road);
                        float along = (RoadLine(seg) + RoadLine(seg + 1)) / 2f + Range(-6f, 6f);
                        float curb = line + side * (LaneOffset + 1f);
                        Vector3 p = axis == 0 ? new Vector3(curb, 0f, along) : new Vector3(along, 0f, curb);
                        if (p.magnitude < 14f) continue;   // keep the start clear
                        // Right-hand traffic: on the +X side you face +Z; on the -Z side you face +X.
                        float yaw = axis == 0 ? (side > 0 ? 0f : 180f) : (side < 0 ? 90f : -90f);
                        PlaceCar(cars, root, p, yaw);
                    }
    }

    // ------------------------------------------------------------------ road markings

    class MarkingMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> triangles = new List<int>();

        // A flat white rectangle on the ground (size.x along X, size.y along Z).
        public void Quad(Vector3 center, Vector2 size, float y)
        {
            int i = vertices.Count;
            float hx = size.x / 2f, hz = size.y / 2f;
            vertices.Add(new Vector3(center.x - hx, y, center.z - hz));
            vertices.Add(new Vector3(center.x - hx, y, center.z + hz));
            vertices.Add(new Vector3(center.x + hx, y, center.z + hz));
            vertices.Add(new Vector3(center.x + hx, y, center.z - hz));
            triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        public Mesh Save(string path)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.name = "Road Markings";
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            var normals = new Vector3[vertices.Count];
            var uvs = new Vector2[vertices.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }

    // Dashed center lines between crossings, zebra crossings at every crossing.
    static void AddRoadMarkings(MarkingMesh m)
    {
        const float y = 0.012f;
        int roads = Blocks + 1;
        for (int r = 0; r < roads; r++)
        {
            float line = RoadLine(r);
            for (int seg = 0; seg < Blocks; seg++)
            {
                float a = RoadLine(seg) + RoadWidth / 2f + 2.6f, b = RoadLine(seg + 1) - RoadWidth / 2f - 2.6f;
                for (float p = a + 1f; p < b; p += 3.5f)
                {
                    m.Quad(new Vector3(line, 0f, p), new Vector2(0.16f, 2f), y);   // road along Z
                    m.Quad(new Vector3(p, 0f, line), new Vector2(2f, 0.16f), y);   // road along X
                }
            }
        }

        for (int ix = 0; ix < roads; ix++)
            for (int iz = 0; iz < roads; iz++)
            {
                Vector3 c = new Vector3(RoadLine(ix), 0f, RoadLine(iz));
                foreach (Vector3 dir in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
                {
                    Vector3 next = c + dir * Pitch;
                    if (Mathf.Abs(next.x) > RoadHalf + 0.1f || Mathf.Abs(next.z) > RoadHalf + 0.1f) continue;
                    Vector3 zone = c + dir * (RoadWidth / 2f + 1.3f);
                    Vector3 across = Vector3.Cross(Vector3.up, dir);
                    for (int s = 0; s < 8; s++)
                    {
                        Vector3 p = zone + across * (-3.15f + s * 0.9f);
                        bool alongZ = Mathf.Abs(dir.z) > 0.5f;
                        m.Quad(p, alongZ ? new Vector2(0.45f, 2f) : new Vector2(2f, 0.45f), y);
                    }
                }
            }
    }

    // ------------------------------------------------------------------ materials

    static Mats BuildMaterials()
    {
        return new Mats
        {
            asphalt = Mat("City_Asphalt", Color.white, MakeTexture("Asphalt", AsphaltPixels, 256), 0.12f, new Vector2(64f, 64f)),
            lot = Mat("City_ParkingLot", new Color(0.85f, 0.85f, 0.88f), MakeTexture("Asphalt", AsphaltPixels, 256), 0.12f, new Vector2(4f, 4f)),
            sidewalk = Mat("City_Sidewalk", Color.white, MakeTexture("Sidewalk", SidewalkPixels, 128), 0.2f, new Vector2(5f, 5f)),
            grass = Mat("City_Grass", Color.white, MakeTexture("Grass", GrassPixels, 128), 0.05f, new Vector2(4f, 4f)),
            marking = Mat("City_Marking", new Color(0.95f, 0.95f, 0.9f), null, 0.2f, Vector2.one),
            barrier = Mat("City_Barrier", Color.white, MakeTexture("Barrier", BarrierPixels, 64), 0.3f, new Vector2(HalfSize, 1f)),
            pole = Mat("City_LampPole", new Color(0.2f, 0.22f, 0.25f), null, 0.5f, Vector2.one),
            glow = Mat("City_LampGlow", new Color(1f, 0.9f, 0.7f), null, 0.5f, Vector2.one, new Color(1f, 0.8f, 0.5f) * 2.2f),
            trunk = Mat("City_TreeTrunk", new Color(0.42f, 0.28f, 0.17f), null, 0.1f, Vector2.one),
            leaves = Mat("City_Leaves", new Color(0.3f, 0.62f, 0.25f), null, 0.15f, Vector2.one),
            pool = PoolMaterial(),
        };
    }

    // Night: a soft warm circle of light on the ground (additive, lights nothing, costs nothing).
    static Material PoolMaterial()
    {
        Texture2D tex = MakeTexture("LampPool", PoolPixels, 128);
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        string path = MaterialDir + "/City_LampPool.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", tex);
        mat.SetFloat("_Surface", 1f);   // transparent
        mat.SetFloat("_Blend", 2f);     // additive
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", new Color(1f, 0.72f, 0.4f, 0.55f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Color PoolPixels(int x, int y, int size, System.Random noise)
    {
        float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        float a = Mathf.Clamp01(1f - d);
        a = a * a * (3f - 2f * a);   // smooth edge
        return new Color(1f, 1f, 1f, a);
    }

    static Material Mat(string name, Color color, Texture2D texture, float smoothness, Vector2 tiling, Color? emission = null)
    {
        string path = MaterialDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetTexture("_BaseMap", texture);
        mat.SetTextureScale("_BaseMap", tiling);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // The packs were made for the old built-in pipeline: same textures and colors, URP Lit shader.
    public static void ConvertToUrp(string folder)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder.TrimEnd('/') }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat == null || mat.shader == lit) continue;
            if (!mat.shader.name.StartsWith("Standard") && !mat.shader.name.StartsWith("Legacy")) continue;

            Texture texture = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            Vector2 tiling = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
            Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            float gloss = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.2f;
            float metal = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
            bool glows = mat.IsKeywordEnabled("_EMISSION");
            Color emission = glows && mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
            Texture emissionMap = glows && mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;

            mat.shader = lit;
            mat.SetTexture("_BaseMap", texture);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", Mathf.Min(gloss, 0.6f));
            mat.SetFloat("_Metallic", metal);
            if (glows)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                mat.SetTexture("_EmissionMap", emissionMap);
            }
            EditorUtility.SetDirty(mat);
        }
    }

    // ------------------------------------------------------------------ textures (generated)

    delegate Color PixelFunc(int x, int y, int size, System.Random noise);

    static Texture2D MakeTexture(string name, PixelFunc pixel, int size)
    {
        string path = TextureDir + "/" + name + ".png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var noise = new System.Random(name.GetHashCode());
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixel(x, y, size, noise));
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 4;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Color AsphaltPixels(int x, int y, int size, System.Random noise)
    {
        float v = 0.21f + (float)noise.NextDouble() * 0.05f;
        if (noise.NextDouble() < 0.02) v += 0.12f;                       // light grains
        float patch = Mathf.PerlinNoise(x * 0.04f, y * 0.04f) * 0.04f;  // soft patches
        return new Color(v + patch, v + patch, v + patch + 0.01f);
    }

    static Color SidewalkPixels(int x, int y, int size, System.Random noise)
    {
        int tile = size / 4;
        bool grout = x % tile < 2 || y % tile < 2;
        if (grout) return new Color(0.45f, 0.45f, 0.47f);
        float tileShade = Mathf.PerlinNoise(x / tile * 3.1f, y / tile * 2.7f) * 0.08f;
        float v = 0.66f + tileShade + (float)noise.NextDouble() * 0.03f;
        return new Color(v, v, v * 1.01f);
    }

    static Color GrassPixels(int x, int y, int size, System.Random noise)
    {
        float blotch = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
        float g = 0.5f + blotch * 0.15f + (float)noise.NextDouble() * 0.08f;
        return new Color(0.26f + blotch * 0.08f, g, 0.2f);
    }

    static Color BarrierPixels(int x, int y, int size, System.Random noise)
    {
        bool red = x < size / 2;
        return red ? new Color(0.85f, 0.15f, 0.12f) : new Color(0.95f, 0.95f, 0.95f);
    }

    // ------------------------------------------------------------------ helpers

    static float Range(float min, float max) { return min + (float)rng.NextDouble() * (max - min); }

    // A flat box without a collider (ground, sidewalks, grass).
    static void Slab(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        SetStatic(go);
    }

    static Bounds RendererBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static void SetStatic(GameObject go)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
