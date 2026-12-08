using UnityEngine;

// Replaces the cube look with a 3D model (monster prefab) and drives its animations.
// The cube's collider and scripts stay as they are, only the visual changes.
public class CharacterModel : MonoBehaviour
{
    public GameObject modelPrefab;                 // e.g. SlimePolyart, TurtleShellPolyart
    public float modelScale = 1f;
    public Vector3 modelOffset = new Vector3(0, -0.5f, 0); // cube center is 0.5 above the floor
    public float turnSpeed = 12f;

    [Header("Animator state names")]
    public string idleState = "IdleBattle";
    public string moveState = "WalkFWD";
    public string hitState = "GetHit";
    public float hitDuration = 0.4f;

    Transform model;
    Animator animator;
    Vector3 lastPosition;
    string currentState;
    float hitUntil;

    void Start()
    {
        if (modelPrefab == null) return; // no model assigned: keep the cube

        GetComponent<MeshRenderer>().enabled = false;

        model = Instantiate(modelPrefab, transform).transform;
        model.localPosition = modelOffset;
        model.localRotation = Quaternion.identity;
        model.localScale = Vector3.one * modelScale;

        animator = model.GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;

        lastPosition = transform.position;
    }

    void LateUpdate()
    {
        if (model == null) return;

        Vector3 delta = transform.position - lastPosition;
        delta.y = 0;
        lastPosition = transform.position;

        bool hit = Time.time < hitUntil;
        bool moving = delta.sqrMagnitude > 0.000001f;

        // Turn the model toward where it walks (the root object itself does not rotate).
        if (moving && !hit)
        {
            Quaternion target = Quaternion.LookRotation(delta.normalized);
            model.rotation = Quaternion.Slerp(model.rotation, target, turnSpeed * Time.deltaTime);
        }

        if (!hit) Play(moving ? moveState : idleState);
    }

    public void PlayHit()
    {
        if (model == null) return;
        hitUntil = Time.time + hitDuration;
        Play(hitState, true);
    }

    void Play(string state, bool restart = false)
    {
        if (animator == null || (state == currentState && !restart)) return;
        animator.CrossFadeInFixedTime(state, 0.1f, 0, 0f);
        currentState = state;
    }
}
