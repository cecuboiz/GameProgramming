using UnityEngine;
using UnityEngine.Rendering;

// A gun hidden in a back alley or a park (#30). It floats, spins and glows in its color,
// and a faint light beam goes up into the sky so you know roughly where to look.
// Walk (or drive) into it: the gun is yours and goes straight into your hand.
public class WeaponPickup : MonoBehaviour
{
    public int weaponIndex;

    Transform gun;
    Light glow;
    float phase;

    // Same colors as the gun badges on the cards (#25).
    public static Color ColorFor(int index)
    {
        switch (index)
        {
            case 1: return new Color(0.35f, 0.65f, 1f);    // rifle: blue
            case 2: return new Color(1f, 0.35f, 0.3f);     // hand cannon: red
            case 3: return new Color(0.45f, 1f, 0.45f);    // scatter gun: green
            default: return new Color(1f, 0.8f, 0.2f);     // pistol: gold
        }
    }

    public static WeaponPickup Create(WeaponRoster roster, int index, Vector3 position, Material beamMaterial)
    {
        Color color = ColorFor(index);
        var go = new GameObject("Hidden " + Upgrades.WeaponTitle(index));
        go.transform.position = new Vector3(position.x, 0f, position.z);
        var trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.2f;
        trigger.center = new Vector3(0f, 0.8f, 0f);
        var pickup = go.AddComponent<WeaponPickup>();
        pickup.weaponIndex = index;
        pickup.phase = Random.value * 10f;

        // The gun model, about 1.2 m long so it is easy to see.
        WeaponRoster.Weapon weapon = roster != null ? roster.Get(index) : null;
        if (weapon != null && weapon.prefab != null)
        {
            var holder = new GameObject("Gun").transform;
            holder.SetParent(go.transform, false);
            holder.localPosition = Vector3.up * 1.1f;
            GameObject model = Instantiate(weapon.prefab, holder);
            model.SetActive(true);
            CharacterModel.RemoveColliders(model);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            Bounds b = RenderBounds(model);
            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (longest > 0.001f) model.transform.localScale *= 1.2f / longest;
            model.transform.localPosition = -(RenderBounds(model).center - holder.position);   // centered on the holder
            pickup.gun = holder;
        }

        // Colored light around it (lights up the alley walls).
        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = Vector3.up * 1.4f;
        pickup.glow = lightGo.AddComponent<Light>();
        pickup.glow.type = LightType.Point;
        pickup.glow.color = color;
        pickup.glow.range = 7f;
        pickup.glow.intensity = 4f;
        pickup.glow.shadows = LightShadows.None;

        // Glowing ring on the ground + light beam to the sky.
        if (beamMaterial != null)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 0.35f));
            AddGlowShape(go.transform, "Ring", new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.01f, 2.4f), beamMaterial, block);
            AddGlowShape(go.transform, "Beam", new Vector3(0f, 20f, 0f), new Vector3(0.6f, 20f, 0.6f), beamMaterial, block);
        }
        return pickup;
    }

    static void AddGlowShape(Transform parent, string name, Vector3 position, Vector3 scale, Material material, MaterialPropertyBlock block)
    {
        var shape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shape.name = name;
        Destroy(shape.GetComponent<Collider>());
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = position;
        shape.transform.localScale = scale;
        var r = shape.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.SetPropertyBlock(block);
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static Bounds RenderBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    void Update()
    {
        float t = Time.time + phase;
        if (gun != null)
        {
            gun.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            gun.localPosition = Vector3.up * (1.1f + Mathf.Sin(t * 2.2f) * 0.15f);
        }
        if (glow != null) glow.intensity = 3.2f + Mathf.Sin(t * 4f) * 1.2f;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        PlayerController player = PlayerController.Instance;
        if (player == null || player.IsDead) return;

        Upgrades.FindWeapon(weaponIndex);
        Color color = ColorFor(weaponIndex);
        DamageNumbers.Show(transform.position + Vector3.up * 2.4f, Upgrades.WeaponTitle(weaponIndex) + " FOUND!", color, 1.6f);
        Effects.CoinSparkle(transform.position + Vector3.up * 1.1f);
        SoundFX.Play(SoundFX.Sound.LevelUp, 0f);
        Stage.Shake(0.15f);
        GameInput.Rumble(0.3f, 0.6f, 0.25f);
        Debug.Log($"Found the {Upgrades.WeaponTitle(weaponIndex)} ({Upgrades.OwnedWeaponCount}/{Upgrades.WeaponSlots})");
        Destroy(gameObject);
    }
}
