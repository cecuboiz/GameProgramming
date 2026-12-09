using UnityEngine;

// A broken street lamp (night city): mostly on, sometimes it buzzes off and on a few times.
// The lamp is placed by the city builder; this only switches its glow and light circle.
public class LampFlicker : MonoBehaviour
{
    public Renderer[] lights;
    public float minWait = 1.5f;     // seconds of steady light between flicker bursts
    public float maxWait = 6f;

    float nextChange;
    int flickersLeft;
    bool on = true;

    void Start()
    {
        nextChange = Time.time + Random.Range(0f, maxWait);
    }

    void Update()
    {
        if (Time.time < nextChange) return;

        if (flickersLeft <= 0 && on)
        {
            flickersLeft = Random.Range(2, 6) * 2;   // off/on pairs: always ends switched on
        }

        if (flickersLeft > 0)
        {
            Set(!on);
            flickersLeft--;
            // Slow enough never to flash more than a few times a second.
            nextChange = Time.time + Random.Range(0.12f, on ? 0.35f : 0.5f);
            if (flickersLeft == 0) nextChange = Time.time + Random.Range(minWait, maxWait);
        }
    }

    void Set(bool value)
    {
        on = value;
        foreach (Renderer r in lights)
            if (r != null) r.enabled = value;
    }
}
