using UnityEngine;
using UnityEngine.UI;

// On-screen control hint that changes with the device in use (#28),
// e.g. "ESC = resume" on keyboard and "START = resume" on a gamepad.
// With hideAfter > 0 it fades out after that many seconds (start-of-game hint).
[RequireComponent(typeof(Text))]
public class InputPrompt : MonoBehaviour
{
    [TextArea] public string keyboardMouse;
    [TextArea] public string gamepad;
    public float hideAfter = 0f;
    public float fadeTime = 1f;

    Text text;
    float startTime;
    Color baseColor;

    void Awake()
    {
        text = GetComponent<Text>();
        baseColor = text.color;
        startTime = Time.unscaledTime;
    }

    void Update()
    {
        string wanted = GameInput.Prompt(keyboardMouse, gamepad);
        if (text.text != wanted) text.text = wanted;

        if (hideAfter > 0f)
        {
            float t = (Time.unscaledTime - startTime - hideAfter) / fadeTime;
            Color c = baseColor;
            c.a = baseColor.a * (1f - Mathf.Clamp01(t));
            text.color = c;
            if (t >= 1f) gameObject.SetActive(false);
        }
    }
}
