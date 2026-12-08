using UnityEngine;
using UnityEngine.UI;

// Floating numbers over the 3D world: "-1" when a monster is hit, "+2" gold coins when it dies.
// Lives on the HUD canvas; texts are pooled and follow their world position on screen.
public class DamageNumbers : MonoBehaviour
{
    public static DamageNumbers Instance { get; private set; }

    public int poolSize = 32;
    public int fontSize = 44;
    public float lifeTime = 0.8f;
    public float riseSpeed = 1.6f;        // meters per second, in the world

    class Item
    {
        public RectTransform rect;
        public Text text;
        public CanvasGroup group;
        public Vector3 worldPos;
        public float born;
        public float scale;
        public bool active;
    }

    Item[] items;
    int next;
    RectTransform canvasRect;
    Camera cam;

    void Awake()
    {
        Instance = this;
        canvasRect = GetComponent<RectTransform>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        items = new Item[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            var go = new GameObject("Damage Number", typeof(RectTransform), typeof(CanvasGroup), typeof(Text));
            go.transform.SetParent(transform, false);
            var item = new Item
            {
                rect = go.GetComponent<RectTransform>(),
                text = go.GetComponent<Text>(),
                group = go.GetComponent<CanvasGroup>(),
            };
            item.rect.sizeDelta = new Vector2(200, 80);
            item.text.font = font;
            item.text.fontSize = fontSize;
            item.text.fontStyle = FontStyle.Bold;
            item.text.alignment = TextAnchor.MiddleCenter;
            item.text.horizontalOverflow = HorizontalWrapMode.Overflow;
            item.text.raycastTarget = false;
            item.group.blocksRaycasts = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            go.SetActive(false);
            items[i] = item;
        }
    }

    public static void Show(Vector3 worldPos, string text, Color color, float scale = 1f)
    {
        if (Instance != null) Instance.ShowInternal(worldPos, text, color, scale);
    }

    void ShowInternal(Vector3 worldPos, string content, Color color, float scale)
    {
        Item item = items[next];               // reuse the oldest one if all are busy
        next = (next + 1) % items.Length;

        // Small random spread so numbers from the same spot don't stack exactly.
        worldPos += new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.15f, 0.15f));
        item.worldPos = worldPos;
        item.born = Time.time;
        item.scale = scale;
        item.text.text = content;
        item.text.color = color;
        item.active = true;
        item.rect.gameObject.SetActive(true);
        Place(item, 0f);
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        foreach (Item item in items)
        {
            if (!item.active) continue;
            float age = (Time.time - item.born) / lifeTime;
            if (age >= 1f)
            {
                item.active = false;
                item.rect.gameObject.SetActive(false);
                continue;
            }
            Place(item, age);
        }
    }

    void Place(Item item, float age)
    {
        if (cam == null) return;
        Vector3 world = item.worldPos + Vector3.up * riseSpeed * age * lifeTime;
        Vector3 screen = cam.WorldToScreenPoint(world);
        if (screen.z < 0f) { item.group.alpha = 0f; return; }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
        item.rect.anchoredPosition = local;

        // Pop in big, settle, then fade out during the last 40%.
        float pop = age < 0.15f ? Mathf.Lerp(1.6f, 1f, age / 0.15f) : 1f;
        item.rect.localScale = Vector3.one * item.scale * pop;
        item.group.alpha = age < 0.6f ? 1f : 1f - (age - 0.6f) / 0.4f;
    }
}
