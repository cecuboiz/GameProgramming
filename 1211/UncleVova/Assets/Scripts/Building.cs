using UnityEngine;
using UnityEngine.Rendering;

// A city building (#29). The camera makes it see-through (shadow only)
// while it stands between the camera and the hero.
public class Building : MonoBehaviour
{
    public Renderer[] renderers;   // filled by the city builder

    bool seeThrough;

    public void SetSeeThrough(bool on)
    {
        if (on == seeThrough || renderers == null) return;
        seeThrough = on;
        foreach (Renderer r in renderers)
            if (r != null) r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
    }
}
