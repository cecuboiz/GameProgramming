using System.Collections.Generic;
using UnityEngine;

// Replaces the cube look with a 3D model (monster or hero prefab) and drives its animations.
// The object's collider and gameplay scripts stay as they are, only the visual changes.
public class CharacterModel : MonoBehaviour
{
    public GameObject modelPrefab;
    public float modelScale = 1f;
    public Vector3 modelOffset = new Vector3(0, -0.5f, 0); // object center is 0.5 above the floor
    public Material materialOverride;                     // e.g. red slime
    public RuntimeAnimatorController controllerOverride;  // our own animator (zombie: simple idle / walk / die states)
    public float turnSpeed = 12f;
    public float selfLight = 0f;   // 0..1: the model lights itself (monsters stay visible in the dark night city)

    [Header("Animator state names")]
    public string idleState = "IdleBattle";
    public string moveState = "WalkFWD";
    public string hitState = "GetHit";
    public string dieState = "Die";
    public float hitDuration = 0.4f;

    Transform model;
    Animator animator;
    Vector3 lastPosition;
    string currentState;
    float hitUntil;
    bool dead;
    Vector3 aimDirection;
    float aimUntil;

    // Hit flash + squash ("punch") feedback
    Renderer[] renderers;
    Material[][] normalMaterials;
    bool flashing;
    float flashUntil;
    float punch;

    // Color tint (ice = blue, poison = green), not shown during the white flash
    Color tint = Color.white;
    Color appliedTint = Color.white;
    MaterialPropertyBlock tintBlock;

    // Gun in the right hand (#24)
    WeaponRoster.Weapon weapon;
    GameObject weaponModel;

    // Used by the player: take model + animation names from the chosen hero.
    public void Configure(HeroRoster.Hero hero)
    {
        modelPrefab = hero.prefab;
        modelScale = hero.gameScale;
        idleState = hero.idleState;
        moveState = hero.moveState;
        hitState = hero.hitState;
        dieState = hero.dieState;
    }

    void Start()
    {
        if (modelPrefab == null) return; // no model assigned: keep the cube

        MeshRenderer cube = GetComponent<MeshRenderer>();
        if (cube != null) cube.enabled = false;

        model = Instantiate(modelPrefab, transform).transform;
        model.localPosition = modelOffset;
        model.localRotation = Quaternion.identity;
        model.localScale = Vector3.one * modelScale;
        RemoveColliders(model.gameObject);

        if (materialOverride != null)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = materialOverride;
                r.sharedMaterials = mats;
            }
        }

        if (selfLight > 0f)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = SelfLit(mats[i], selfLight);
                r.sharedMaterials = mats;
            }
        }

        animator = model.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            if (controllerOverride != null) animator.runtimeAnimatorController = controllerOverride;
        }

        if (weapon != null) ApplyWeapon();
        CacheRenderers();
        lastPosition = transform.position;
    }

    // A copy of the material that glows with its own texture (emission = base map * amount).
    // Shared by all models that use the same material, so 100 zombies make 1 extra material.
    static readonly Dictionary<Material, Material> selfLitCache = new Dictionary<Material, Material>();

    static Material SelfLit(Material source, float amount)
    {
        if (source == null || !source.HasProperty("_EmissionColor")) return source;
        if (selfLitCache.TryGetValue(source, out Material lit) && lit != null) return lit;
        lit = new Material(source) { name = source.name + " (self lit)" };
        Texture texture = lit.HasProperty("_BaseMap") ? lit.GetTexture("_BaseMap") : lit.mainTexture;
        if (lit.HasProperty("_EmissionMap")) lit.SetTexture("_EmissionMap", texture);
        Color baseColor = lit.HasProperty("_BaseColor") ? lit.GetColor("_BaseColor") : Color.white;
        lit.SetColor("_EmissionColor", baseColor * amount);
        lit.EnableKeyword("_EMISSION");
        lit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        selfLitCache[source] = lit;
        return lit;
    }

    void CacheRenderers()
    {
        renderers = model.GetComponentsInChildren<Renderer>();
        normalMaterials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
            normalMaterials[i] = renderers[i].sharedMaterials;
        appliedTint = Color.white;
    }

    // Puts this gun in the right hand and switches to its stance (pistol / rifle animations).
    public void SetWeapon(WeaponRoster.Weapon newWeapon)
    {
        weapon = newWeapon;
        if (model == null || weapon == null) return;   // Start() applies it later

        if (flashing)   // put the normal materials back before the renderer list changes
        {
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterials = normalMaterials[i];
            flashing = false;
        }
        ApplyWeapon();
        CacheRenderers();
    }

    void ApplyWeapon()
    {
        Transform hand = FindChild(model, "hand_r");
        if (hand != null)
        {
            if (weaponModel != null) DestroyImmediate(weaponModel);
            foreach (Transform child in hand)   // the model's own built-in gun
                if (child.name.Contains("Pistol") || child.name.Contains("Rifle")) child.gameObject.SetActive(false);

            if (weapon.prefab != null)
            {
                weaponModel = Instantiate(weapon.prefab, hand);
                weaponModel.name = "Weapon " + weapon.title;
                weaponModel.transform.localPosition = weapon.gripPosition;
                weaponModel.transform.localRotation = weapon.gripRotation;
                weaponModel.SetActive(true);
                RemoveColliders(weaponModel);
            }
        }

        if (animator != null && weapon.controller != null)
        {
            animator.runtimeAnimatorController = weapon.controller;
            idleState = weapon.idleState;
            moveState = weapon.moveState;
            hitState = weapon.hitState;
            dieState = weapon.dieState;
            currentState = null;   // replay idle / move in the new stance
        }
    }

    // Models are only for looks: their own colliders would block movement and balls (#29).
    public static void RemoveColliders(GameObject go)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = false;
            Destroy(c);
        }
    }

    static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    void LateUpdate()
    {
        if (model == null) return;
        UpdateFeedback();
        if (dead) return;

        Vector3 delta = transform.position - lastPosition;
        delta.y = 0;
        lastPosition = transform.position;

        bool hit = Time.time < hitUntil;
        bool moving = delta.sqrMagnitude > 0.000001f;

        // Face the aim direction while shooting, otherwise face where we walk.
        Vector3 look = Time.time < aimUntil ? aimDirection : (moving && !hit ? delta.normalized : Vector3.zero);
        if (look != Vector3.zero)
        {
            Quaternion target = Quaternion.LookRotation(look);
            model.rotation = Quaternion.Slerp(model.rotation, target, turnSpeed * Time.deltaTime);
        }

        if (!hit) Play(moving ? moveState : idleState);
    }

    // Briefly swaps every material to a flat flash material and makes the model pop.
    public void Flash(Material flashMaterial, float duration)
    {
        if (model == null || flashMaterial == null) return;
        foreach (Renderer r in renderers)
        {
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = flashMaterial;
            r.sharedMaterials = mats;
        }
        flashing = true;
        flashUntil = Time.time + duration;
        punch = 1f;
    }

    void UpdateFeedback()
    {
        if (flashing && Time.time >= flashUntil)
        {
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterials = normalMaterials[i];
            flashing = false;
        }

        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 6f);
        model.localScale = Vector3.one * modelScale * (1f + 0.25f * punch);

        Color wanted = flashing ? Color.white : tint;
        if (wanted != appliedTint)
        {
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            tintBlock.Clear();
            if (wanted != Color.white)
            {
                tintBlock.SetColor("_BaseColor", wanted);   // URP Lit
                tintBlock.SetColor("_Color", wanted);       // older shaders
            }
            foreach (Renderer r in renderers) r.SetPropertyBlock(tintBlock);
            appliedTint = wanted;
        }
    }

    public void SetTint(Color color)
    {
        tint = color;
    }

    // Hide / show the model (used for blinking while invincible).
    public void SetVisible(bool visible)
    {
        if (renderers == null) return;
        foreach (Renderer r in renderers)
            if (r != null) r.enabled = visible;
    }

    public void FaceDirection(Vector3 direction)
    {
        direction.y = 0;
        if (direction.sqrMagnitude < 0.0001f) return;
        aimDirection = direction.normalized;
        aimUntil = Time.time + 0.3f;
    }

    public void PlayHit()
    {
        if (model == null || dead) return;
        hitUntil = Time.time + hitDuration;
        Play(hitState, true);
    }

    // Any other animation (e.g. a boss taunt); walking resumes after duration.
    public void PlayAction(string state, float duration)
    {
        if (model == null || dead) return;
        hitUntil = Time.time + duration;
        Play(state, true);
    }

    public void PlayDie()
    {
        if (model == null || dead) return;
        Play(dieState, true);
        dead = true;
    }

    void Play(string state, bool restart = false)
    {
        if (animator == null || string.IsNullOrEmpty(state)) return;
        if (state == currentState && !restart) return;
        animator.CrossFadeInFixedTime(state, 0.1f, 0, 0f);
        currentState = state;
    }
}
