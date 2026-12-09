using UnityEngine;
using UnityEngine.UI;

// Boss HP bar at the top of the screen + a flashing "BOSS INCOMING!" warning.
public class BossBar : MonoBehaviour
{
    public GameObject root;            // name + bar, hidden when there is no boss
    public Text nameText;
    public RectTransform fill;         // anchorMax.x = HP fraction
    public Text warningText;
    public float warningTime = 2.5f;

    Boss lastBoss;
    float warningUntil;
    float shownFraction = 1f;

    void Start()
    {
        if (root != null) root.SetActive(false);
        if (warningText != null) warningText.gameObject.SetActive(false);
    }

    void Update()
    {
        Boss boss = Boss.Current;
        bool show = boss != null && !boss.Monster.IsDead;

        if (boss != null && boss != lastBoss)
        {
            warningUntil = Time.unscaledTime + warningTime;
            if (nameText != null) nameText.text = boss.displayName;
            shownFraction = 1f;
        }
        lastBoss = boss;

        if (root != null && root.activeSelf != show) root.SetActive(show);
        if (show && fill != null)
        {
            float target = Mathf.Clamp01(boss.Monster.Hp / (float)Mathf.Max(1, boss.Monster.maxHp));
            shownFraction = Mathf.MoveTowards(shownFraction, target, Time.unscaledDeltaTime * 1.5f);
            fill.anchorMax = new Vector2(shownFraction, 1f);
        }

        if (warningText != null)
        {
            bool warn = Time.unscaledTime < warningUntil;
            if (warningText.gameObject.activeSelf != warn) warningText.gameObject.SetActive(warn);
            if (warn)
            {
                Color c = warningText.color;
                c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 12f);
                warningText.color = c;
            }
        }
    }
}
