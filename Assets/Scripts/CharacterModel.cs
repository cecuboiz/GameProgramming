using UnityEngine;

// Replaces the cube look with a 3D model (monster or hero prefab) and drives its animations.
// The object's collider and gameplay scripts stay as they are, only the visual changes.
public class CharacterModel : MonoBehaviour
{
    public GameObject modelPrefab;
    public float modelScale = 1f;
    public Vector3 modelOffset = new Vector3(0, -0.5f, 0); // object center is 0.5 above the floor
    public Material materialOverride;                     // e.g. red slime
    public float turnSpeed = 12f;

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

        if (materialOverride != null)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = materialOverride;
                r.sharedMaterials = mats;
            }
        }

        animator = model.GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;

        lastPosition = transform.position;
    }

    void LateUpdate()
    {
        if (model == null || dead) return;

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
