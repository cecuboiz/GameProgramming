using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Red arrows on the screen edge that point at monsters you can't see (behind you or to the side).
// Top of the screen = where the camera looks, bottom = behind you. Closer = bigger and brighter.
// The boss gets a big orange arrow.
public class ThreatIndicators : MonoBehaviour
{
    public int maxArrows = 8;
    public float range = 30f;            // meters: monsters further away get no arrow
    public float edgeMargin = 80f;       // canvas units from the screen edge
    public Color color = new Color(1f, 0.22f, 0.18f);
    public Color bossColor = new Color(1f, 0.6f, 0.1f);

    RectTransform canvasRect;
    RectTransform[] arrows;
    Text[] texts;
    Camera cam;
    readonly List<Monster> targets = new List<Monster>();

    void Start()
    {
        canvasRect = GetComponent<RectTransform>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        arrows = new RectTransform[maxArrows];
        texts = new Text[maxArrows];
        for (int i = 0; i < maxArrows; i++)
        {
            var go = new GameObject("Threat Arrow " + i, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();   // under the menus and cards
            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = "▲";
            text.fontSize = 64;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            arrows[i] = text.rectTransform;
            arrows[i].sizeDelta = new Vector2(90f, 90f);
            texts[i] = text;
            go.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        PlayerController player = PlayerController.Instance;
        bool show = cam != null && player != null && !player.IsDead && Time.timeScale > 0f && Stage.Instance != null;

        targets.Clear();
        if (show)
        {
            Vector3 hero = player.CameraFocus;
            foreach (Monster m in Monster.Alive)
            {
                if (m == null || m.IsDead) continue;
                Vector3 to = m.transform.position - hero;
                to.y = 0f;
                if (to.sqrMagnitude > range * range || OnScreen(m.transform.position + Vector3.up * 0.5f)) continue;
                targets.Add(m);
            }
            targets.Sort((a, b) => Dist(a, hero).CompareTo(Dist(b, hero)));
        }

        Vector2 half = canvasRect.rect.size / 2f - new Vector2(edgeMargin, edgeMargin);
        Vector3 forward = show ? Stage.Instance.FlatForward : Vector3.forward;
        Vector3 right = show ? Stage.Instance.FlatRight : Vector3.right;

        for (int i = 0; i < arrows.Length; i++)
        {
            bool on = i < targets.Count;
            if (arrows[i].gameObject.activeSelf != on) arrows[i].gameObject.SetActive(on);
            if (!on) continue;

            Monster m = targets[i];
            Vector3 to = m.transform.position - player.CameraFocus;
            to.y = 0f;
            float distance = to.magnitude;
            Vector2 dir = new Vector2(Vector3.Dot(to, right), Vector3.Dot(to, forward));
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();

            // Onto the edge of the screen (a rectangle), in that direction.
            float scale = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
            arrows[i].anchoredPosition = dir * scale;
            arrows[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);

            float near = 1f - Mathf.Clamp01((distance - 4f) / (range - 4f));   // 1 = very close
            bool boss = m.GetComponent<Boss>() != null;
            arrows[i].localScale = Vector3.one * Mathf.Lerp(0.7f, 1.25f, near) * (boss ? 1.6f : 1f);
            Color c = boss ? bossColor : color;
            c.a = Mathf.Lerp(0.35f, 1f, near);
            texts[i].color = c;
        }
    }

    bool OnScreen(Vector3 world)
    {
        Vector3 v = cam.WorldToViewportPoint(world);
        return v.z > 0f && v.x > 0.04f && v.x < 0.96f && v.y > 0.04f && v.y < 0.96f;
    }

    static float Dist(Monster m, Vector3 hero)
    {
        Vector3 d = m.transform.position - hero;
        d.y = 0f;
        return d.sqrMagnitude;
    }
}
