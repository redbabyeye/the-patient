using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runtime-only onboarding: no scene, prefab, or Inspector changes required.
public sealed class LevelBriefing : MonoBehaviour
{
    private static LevelBriefing instance;
    private Action continueAction;
    private string sceneName;
    private float helpUntil;
    private bool pinned;
    private GUIStyle heading;
    private GUIStyle subheading;
    private GUIStyle body;
    private GUIStyle small;
    private GUIStyle button;

    private static readonly Color Panel = new Color(0.035f, 0.055f, 0.065f, 0.96f);
    private static readonly Color Accent = new Color(0.63f, 0.82f, 0.79f, 1f);
    private static readonly Color Muted = new Color(0.72f, 0.77f, 0.77f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    private static LevelBriefing EnsureInstance()
    {
        if (instance != null) return instance;
        return new GameObject("LevelBriefing").AddComponent<LevelBriefing>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    public static void ShowBeforeStart(Action onContinue)
    {
        LevelBriefing overlay = EnsureInstance();
        overlay.continueAction = onContinue;
    }

    private bool IsGameplay => sceneName == "SampleScene" || sceneName == "Level2";

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneName = scene.name;
        continueAction = null;
        pinned = false;
        helpUntil = Time.unscaledTime + 16f;
    }

    private void Update()
    {
        if (!IsGameplay || Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked)
            return;

        if (Input.GetKeyDown(KeyCode.F1))
        {
            bool wasExpanded = pinned || Time.unscaledTime < helpUntil;
            helpUntil = 0f;
            pinned = !wasExpanded;
        }
    }

    private void OnGUI()
    {
        bool briefing = continueAction != null;
        bool gameplay = IsGameplay && Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked;
        if (!briefing && !gameplay) return;

        EnsureStyles();

        Matrix4x4 oldMatrix = GUI.matrix;
        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;
        float scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        try
        {
            GUI.depth = -1000;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.color = Color.white;
            if (briefing)
                DrawBriefing(width, height);
            else if (!LevelMinimap.IsExpanded)
                DrawObjective(width);
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;
            GUI.color = oldColor;
        }
    }

    private void EnsureStyles()
    {
        if (heading != null) return;
        heading = MakeStyle(28, Color.white, true);
        subheading = MakeStyle(16, Accent, true);
        body = MakeStyle(18, Color.white, false);
        small = MakeStyle(15, Muted, false);
        button = new GUIStyle(GUI.skin.button);
        button.fontSize = 19;
        button.fontStyle = FontStyle.Bold;
    }

    private static GUIStyle MakeStyle(int size, Color color, bool bold)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        style.wordWrap = true;
        style.normal.textColor = color;
        style.padding = new RectOffset(0, 0, 0, 0);
        return style;
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawBriefing(float width, float height)
    {
        Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, 0.76f));

        const float w = 700f;
        const float h = 448f;
        float x = (width - w) * 0.5f;
        float y = (height - h) * 0.5f;
        Fill(new Rect(x, y, w, h), Panel);
        Fill(new Rect(x, y, w, 3f), Accent);

        GUI.Label(new Rect(x + 32, y + 22, w - 64, 24), "THE PATIENT  /  ПЕРЕД НАЧАЛОМ", subheading);
        GUI.Label(new Rect(x + 32, y + 52, w - 64, 40), "Найди выход. Ты здесь не один.", heading);
        GUI.Label(new Rect(x + 32, y + 102, w - 64, 72),
            "Ты оказался на заброшенном заводе. Исследуй помещения, собирай ключи и батарейки. Избегай существа и найди путь в подвал, а затем наружу.", body);

        GUI.Label(new Rect(x + 32, y + 184, w - 64, 24), "УПРАВЛЕНИЕ", subheading);
        Fill(new Rect(x + 32, y + 211, w - 64, 1), new Color(1f, 1f, 1f, 0.15f));
        GUI.Label(new Rect(x + 32, y + 220, 310, 28), "W A S D  —  движение", body);
        GUI.Label(new Rect(x + 365, y + 220, 300, 28), "E  —  предметы и двери", body);
        GUI.Label(new Rect(x + 32, y + 253, 310, 28), "Мышь  —  осмотр", body);
        GUI.Label(new Rect(x + 365, y + 253, 300, 28), "F  —  фонарик", body);
        GUI.Label(new Rect(x + 32, y + 286, 310, 28), "Shift  —  бег   /   Space  —  прыжок", body);
        GUI.Label(new Rect(x + 365, y + 286, 300, 28), "R  —  использовать батарейку", body);
        GUI.Label(new Rect(x + 32, y + 326, w - 64, 45),
            "Совет: смотри прямо на дверь. Береги заряд фонарика. M — карта, F1 — подсказки.", small);

        if (GUI.Button(new Rect(x + 32, y + 382, w - 64, 44), "НАЧАТЬ ИГРУ", button))
        {
            Action action = continueAction;
            continueAction = null;
            action?.Invoke();
        }
    }

    private void DrawObjective(float width)
    {
        bool expanded = pinned || Time.unscaledTime < helpUntil;
        const float w = 414f;
        float x = width - w - 22f;
        const float y = 22f;
        float h = expanded ? 230f : 105f;
        Fill(new Rect(x, y, w, h), Panel);
        Fill(new Rect(x, y, 3f, h), Accent);

        bool first = sceneName == "SampleScene";
        GUI.Label(new Rect(x + 17, y + 11, w - 34, 24),
            first ? "ЦЕЛЬ 01  /  ЗАВОД" : "ЦЕЛЬ 02  /  ПОДВАЛ", subheading);
        GUI.Label(new Rect(x + 17, y + 37, w - 34, 48),
            first ? "Ищи ключи и дверь, ведущую в подвал." : "Найди ключ, открой дверь и доберись до выхода.", body);

        if (expanded)
        {
            Fill(new Rect(x + 17, y + 89, w - 34, 1f), new Color(1f, 1f, 1f, 0.15f));
            GUI.Label(new Rect(x + 17, y + 100, w - 34, 105),
                "WASD — движение  /  мышь — обзор\nShift — бег  /  Space — прыжок\nE — взаимодействие\nF — фонарик  /  R — батарейка\nM — карта  /  Береги заряд.", small);
            GUI.Label(new Rect(x + 17, y + 205, w - 34, 20), "F1 — скрыть справку", small);
        }
        else
        {
            GUI.Label(new Rect(x + 17, y + 81, w - 34, 20), "F1 — управление и советы", small);
        }
    }
}
