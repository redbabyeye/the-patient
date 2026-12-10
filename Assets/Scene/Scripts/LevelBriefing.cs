using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// THE PATIENT / unified horror interface. Existing scenes, inspector bindings,
// input, inventory, door logic, and menu event handlers remain intact.
public sealed class LevelBriefing : MonoBehaviour
{
    private static LevelBriefing instance;
    private Action continueAction;
    private string sceneName;
    private bool pinned, menuLoading, menuHelp;
    private float helpUntil;
    private MainMenu mainMenu;
    private GameOverScreen deathScreen;
    private WinMenu winScreen;
    private FlashlightAdvanced flashlight;
    private Camera view;
    private GUIStyle title, heading, body, small, eyebrow, centered, number, button, secondary;
    private Texture2D atmosphere, panelTexture, buttonNormal, buttonHover, buttonDown, buttonQuiet;

    private static readonly Color Ink = new Color32(235, 224, 214, 255);
    private static readonly Color Muted = new Color32(174, 151, 145, 255);
    private static readonly Color Accent = new Color32(205, 66, 65, 255);
    private static readonly Color Edge = new Color32(91, 32, 35, 255);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() { EnsureInstance(); }

    private static LevelBriefing EnsureInstance()
    {
        if (instance != null) return instance;
        return new GameObject("The Patient - Horror UI").AddComponent<LevelBriefing>();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        foreach (Texture2D tex in new[] { atmosphere, panelTexture, buttonNormal, buttonHover, buttonDown, buttonQuiet })
            if (tex != null) Destroy(tex);
        instance = null;
    }

    // MainMenu.StartFirstLevel calls this API; keep its signature unchanged.
    public static void ShowBeforeStart(Action onContinue)
    {
        LevelBriefing overlay = EnsureInstance();
        overlay.menuHelp = false;
        overlay.continueAction = onContinue;
    }

    private bool Gameplay => sceneName == "SampleScene" || sceneName == "Level2";
    private bool IsMenu => sceneName == "MainMenu";
    private bool Dead => deathScreen != null && deathScreen.gameObject.activeInHierarchy;
    private bool Won => winScreen != null && winScreen.gameObject.activeInHierarchy;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneName = scene.name;
        continueAction = null;
        pinned = false;
        menuLoading = false;
        menuHelp = false;
        helpUntil = Time.unscaledTime + 12f;
        mainMenu = null;
        deathScreen = null;
        winScreen = null;
        flashlight = null;
        view = null;
        if (!Gameplay && !IsMenu) return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (IsMenu)
            {
                MainMenu found = root.GetComponentInChildren<MainMenu>(true);
                if (found != null) mainMenu = found;
                // The original background and scene fade remain visible. Only
                // hide the old image-based Start button, not its parent script.
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == "StartButton" && child.GetComponent<UnityEngine.UI.Button>() != null)
                        HideLegacy(child.gameObject);
                continue;
            }

            // The HUD Canvas is nested under the player in both gameplay
            // scenes. Hide its visuals without disabling referenced scripts.
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                if (canvas.name == "Canvas") HideLegacy(canvas.gameObject);
            GameOverScreen death = root.GetComponentInChildren<GameOverScreen>(true);
            if (death != null) { deathScreen = death; HideLegacy(death.gameObject); }
            WinMenu win = root.GetComponentInChildren<WinMenu>(true);
            if (win != null) { winScreen = win; HideLegacy(win.gameObject); }
        }
        if (Gameplay)
        {
            flashlight = FindObjectOfType<FlashlightAdvanced>();
            view = Camera.main;
        }
    }

    private static void HideLegacy(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null) group = target.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private void Update()
    {
        if (!Gameplay || Dead || Won) return;
        if (flashlight == null) flashlight = FindObjectOfType<FlashlightAdvanced>();
        if (view == null) view = Camera.main;
        if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked) return;
        if (Input.GetKeyDown(KeyCode.F1))
        {
            bool expanded = pinned || Time.unscaledTime < helpUntil;
            helpUntil = 0f;
            pinned = !expanded;
        }
    }

    private void OnGUI()
    {
        if (!Gameplay && !IsMenu) return;
        EnsureStyles();
        Matrix4x4 oldMatrix = GUI.matrix;
        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;
        Color oldContent = GUI.contentColor;
        Color oldBackground = GUI.backgroundColor;
        bool oldEnabled = GUI.enabled;
        float scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
        float w = Screen.width / scale, h = Screen.height / scale;
        try
        {
            GUI.depth = -1000;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
            GUI.enabled = true;
            if (continueAction != null) DrawBriefing(w, h);
            else if (IsMenu)
            {
                if (menuLoading) DrawLoading(w, h);
                else if (menuHelp) DrawMenuHelp(w, h);
                else DrawMainMenu(w, h);
            }
            else if (Dead || Won) DrawEnd(w, h, Won);
            else if (Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked) DrawHUD(w, h);
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;
            GUI.color = oldColor;
            GUI.contentColor = oldContent;
            GUI.backgroundColor = oldBackground;
            GUI.enabled = oldEnabled;
        }
    }

    private static GUIStyle LabelStyle(int size, Color color, bool bold, TextAnchor align = TextAnchor.UpperLeft)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontSize = size;
        s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        s.normal.textColor = color;
        s.alignment = align;
        s.wordWrap = true;
        s.padding = new RectOffset(0, 0, 0, 0);
        return s;
    }

    private void EnsureStyles()
    {
        if (title != null) return;
        title = LabelStyle(60, Ink, true, TextAnchor.MiddleCenter);
        heading = LabelStyle(28, Ink, true);
        eyebrow = LabelStyle(12, Accent, true);
        body = LabelStyle(16, Ink, false);
        small = LabelStyle(12, Muted, false);
        centered = LabelStyle(14, Muted, false, TextAnchor.MiddleCenter);
        number = LabelStyle(23, Ink, true);
        atmosphere = MakeAtmosphere();
        panelTexture = MakePanel();
        buttonNormal = MakeButton(new Color32(52, 16, 20, 255), new Color32(119, 41, 45, 255));
        buttonHover = MakeButton(new Color32(91, 24, 29, 255), new Color32(201, 67, 68, 255));
        buttonDown = MakeButton(new Color32(125, 29, 34, 255), new Color32(230, 93, 85, 255));
        buttonQuiet = MakeButton(new Color32(22, 12, 14, 255), new Color32(70, 32, 36, 255));
        button = ButtonStyle(buttonNormal);
        secondary = ButtonStyle(buttonQuiet);
    }

    private GUIStyle ButtonStyle(Texture2D normal)
    {
        GUIStyle s = new GUIStyle(GUI.skin.button);
        s.fontSize = 15;
        s.fontStyle = FontStyle.Bold;
        s.alignment = TextAnchor.MiddleCenter;
        s.wordWrap = false;
        s.border = new RectOffset(5, 5, 5, 5);
        s.padding = new RectOffset(12, 12, 6, 6);
        s.normal.background = normal;
        s.hover.background = buttonHover;
        s.active.background = buttonDown;
        s.focused.background = buttonHover;
        s.onNormal.background = normal;
        s.onHover.background = buttonHover;
        s.onActive.background = buttonDown;
        s.onFocused.background = buttonHover;
        s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = Ink;
        s.onNormal.textColor = s.onHover.textColor = s.onActive.textColor = s.onFocused.textColor = Ink;
        return s;
    }

    private static Texture2D NewTexture(int width, int height, string name, Color32[] pixels)
    {
        Texture2D t = new Texture2D(width, height, TextureFormat.RGBA32, false);
        t.name = name;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        t.SetPixels32(pixels);
        t.Apply(false, true);
        return t;
    }

    // Original, procedural grain and burgundy vignette; no external assets.
    private static Texture2D MakeAtmosphere()
    {
        const int n = 256;
        Color32[] pixels = new Color32[n * n];
        var rng = new System.Random(481);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x + .5f) / n, v = (y + .5f) / n;
            float edge = Mathf.Clamp01(new Vector2((u - .5f) * 1.65f, (v - .5f) * 1.5f).magnitude);
            float stains = Mathf.PerlinNoise(u * 7f + 4f, v * 7f + 3f) * Mathf.Pow(edge, 2f);
            int grain = rng.Next(-3, 4);
            pixels[y * n + x] = new Color32((byte)Mathf.Clamp(5 + (int)(stains * 40f) + grain, 0, 255),
                (byte)Mathf.Clamp(3 + grain, 0, 255), (byte)Mathf.Clamp(5 + grain, 0, 255),
                (byte)Mathf.Clamp(221 + (int)(edge * 29f), 0, 255));
        }
        return NewTexture(n, n, "Patient UI - grain vignette", pixels);
    }

    private static Texture2D MakePanel()
    {
        const int n = 96;
        Color32[] pixels = new Color32[n * n];
        var rng = new System.Random(34);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float t = (float)y / (n - 1);
            int grain = rng.Next(-2, 3);
            pixels[y * n + x] = new Color32((byte)(17 + 10 * t + grain), (byte)(8 + grain), (byte)(11 + grain), 246);
        }
        return NewTexture(n, n, "Patient UI - panel", pixels);
    }

    private static Texture2D MakeButton(Color32 fill, Color32 border)
    {
        const int n = 16;
        Color32[] pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
            pixels[y * n + x] = x == 0 || y == 0 || x == n - 1 || y == n - 1 ? border : fill;
        return NewTexture(n, n, "Patient UI - button", pixels);
    }

    private static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private static void Border(Rect r, Color c)
    {
        Fill(new Rect(r.x, r.y, r.width, 1), c);
        Fill(new Rect(r.x, r.yMax - 1, r.width, 1), c);
        Fill(new Rect(r.x, r.y, 1, r.height), c);
        Fill(new Rect(r.xMax - 1, r.y, 1, r.height), c);
    }

    private void Panel(Rect r)
    {
        Fill(new Rect(r.x + 3, r.y + 5, r.width, r.height), new Color(0, 0, 0, .35f));
        GUI.DrawTexture(r, panelTexture, ScaleMode.StretchToFill);
        Border(r, Edge);
        Fill(new Rect(r.x, r.y, Mathf.Min(48, r.width), 2), Accent);
    }

    private void Backdrop(float w, float h)
    {
        GUI.DrawTexture(new Rect(0, 0, w, h), atmosphere, ScaleMode.StretchToFill);
        Border(new Rect(14, 14, w - 28, h - 28), new Color32(72, 26, 30, 200));
        Fill(new Rect(14, 14, 46, 2), Accent);
        Fill(new Rect(w - 60, h - 16, 46, 2), Accent);
    }

    private void DrawMainMenu(float w, float h)
    {
        Backdrop(w, h);
        float x = w * .5f, y = h * .5f - 215;
        GUI.Label(new Rect(x - 250, y + 6, 500, 24), "S U R V I V A L   /   H O R R O R", centered);
        GUI.Label(new Rect(x - 340, y + 37, 680, 87), "THE PATIENT", title);
        Fill(new Rect(x - 110, y + 136, 220, 2), Accent);
        GUI.Label(new Rect(x - 270, y + 151, 540, 30), "Тишина не означает, что ты один.", centered);
        Rect r = new Rect(x - 180, y + 208, 360, 190);
        Panel(r);
        GUI.Label(new Rect(r.x + 18, r.y + 15, 320, 20), "01  /  ГЛАВНОЕ МЕНЮ", eyebrow);
        if (GUI.Button(new Rect(r.x + 18, r.y + 44, 324, 44), "НАЧАТЬ ИГРУ", button))
        {
            if (mainMenu != null && mainMenu.isActiveAndEnabled) mainMenu.StartFirstLevel();
            else ShowBeforeStart(() => SceneManager.LoadScene("SampleScene"));
        }
        if (GUI.Button(new Rect(r.x + 18, r.y + 97, 324, 35), "УПРАВЛЕНИЕ", secondary)) menuHelp = true;
        if (GUI.Button(new Rect(r.x + 18, r.y + 141, 324, 35), "ВЫХОД", secondary)) Quit();
        GUI.Label(new Rect(x - 180, h - 38, 360, 20), "THE PATIENT   /   НЕ ОГЛЯДЫВАЙСЯ", centered);
    }

    private void DrawControls(Rect r)
    {
        string[] keys = { "WASD", "МЫШЬ", "SHIFT", "SPACE", "E", "F", "R", "F1" };
        string[] actions = { "Движение", "Осмотр", "Бег", "Прыжок", "Предметы и двери", "Фонарик", "Батарейка", "Подсказки" };
        float col = r.width * .5f;
        for (int i = 0; i < keys.Length; i++)
        {
            int c = i / 4, row = i % 4;
            float x = r.x + c * col, y = r.y + row * 31;
            Rect key = new Rect(x, y, 72, 24);
            Fill(key, new Color32(43, 16, 20, 255));
            Border(key, Edge);
            GUI.Label(key, keys[i], centered);
            GUI.Label(new Rect(x + 83, y + 2, col - 91, 25), actions[i], body);
        }
    }

    private void DrawMenuHelp(float w, float h)
    {
        Backdrop(w, h);
        Rect r = new Rect((w - 660) * .5f, (h - 350) * .5f, 660, 350);
        Panel(r);
        GUI.Label(new Rect(r.x + 26, r.y + 23, 600, 20), "THE PATIENT  /  ИНСТРУКЦИЯ", eyebrow);
        GUI.Label(new Rect(r.x + 26, r.y + 51, 600, 40), "Управление", heading);
        DrawControls(new Rect(r.x + 26, r.y + 107, 608, 124));
        GUI.Label(new Rect(r.x + 26, r.y + 246, 608, 30), "Смотри на дверь, чтобы открыть её. Береги заряд фонаря.", body);
        if (GUI.Button(new Rect(r.x + 26, r.y + 292, 608, 39), "НАЗАД", secondary)) menuHelp = false;
    }

    private void DrawBriefing(float w, float h)
    {
        Backdrop(w, h);
        Rect r = new Rect((w - 700) * .5f, (h - 452) * .5f, 700, 452);
        Panel(r);
        GUI.Label(new Rect(r.x + 28, r.y + 20, 644, 22), "ДЕЛО 01  /  ЗАБРОШЕННЫЙ ЗАВОД", eyebrow);
        GUI.Label(new Rect(r.x + 28, r.y + 50, 644, 43), "Найди выход. Ты здесь не один.", heading);
        GUI.Label(new Rect(r.x + 28, r.y + 102, 644, 66), "Ты оказался на заброшенном заводе. Исследуй помещения, собирай ключи и батарейки. Избегай существа, найди путь в подвал, а затем наружу.", body);
        Fill(new Rect(r.x + 28, r.y + 170, 644, 1), Edge);
        GUI.Label(new Rect(r.x + 28, r.y + 182, 644, 23), "УПРАВЛЕНИЕ", eyebrow);
        DrawControls(new Rect(r.x + 28, r.y + 213, 644, 124));
        GUI.Label(new Rect(r.x + 28, r.y + 348, 644, 35), "Совет: ищи предметы внимательно. Смотри прямо на дверь. F1 — помощь.", small);
        if (GUI.Button(new Rect(r.x + 28, r.y + 391, 644, 42), "ВОЙТИ", button))
        {
            Action action = continueAction;
            continueAction = null;
            menuLoading = true;
            action?.Invoke();
        }
    }

    private void DrawLoading(float w, float h)
    {
        Backdrop(w, h);
        GUI.Label(new Rect(0, h * .5f - 20, w, 40), "Не оглядывайся…", centered);
    }

    private void DrawHUD(float w, float h)
    {
        // Compact HUD: only survival resources, objective and real interactions.
        Rect resources = new Rect(24, h - 116, 288, 92);
        Panel(resources);
        float charge = flashlight != null ? Mathf.Clamp(flashlight.lifetime, 0, 100) : 0;
        int batteries = flashlight != null ? Mathf.Max(0, Mathf.FloorToInt(flashlight.batteries)) : 0;
        int keys = PlayerInventory.Instance != null ? PlayerInventory.Instance.keys : 0;
        GUI.Label(new Rect(resources.x + 13, resources.y + 10, 160, 17), "ФОНАРЬ", eyebrow);
        GUI.Label(new Rect(resources.x + 196, resources.y + 6, 80, 31), Mathf.CeilToInt(charge) + "%", number);
        Rect track = new Rect(resources.x + 13, resources.y + 35, 262, 7);
        Fill(track, new Color32(44, 26, 29, 255));
        Fill(new Rect(track.x, track.y, track.width * charge / 100f, track.height), charge <= 15 ? Accent : new Color32(180, 122, 114, 255));
        Fill(new Rect(resources.x + 13, resources.y + 53, 262, 1), Edge);
        GUI.Label(new Rect(resources.x + 13, resources.y + 64, 130, 20), "КЛЮЧИ  /  " + keys.ToString("00"), body);
        GUI.Label(new Rect(resources.x + 139, resources.y + 64, 137, 20), "БАТАРЕИ  /  " + batteries.ToString("00"), body);

        bool expanded = pinned || Time.unscaledTime < helpUntil;
        Rect objective = new Rect(w - 310, 24, 286, expanded ? 179 : 96);
        Panel(objective);
        GUI.Label(new Rect(objective.x + 13, objective.y + 10, 260, 18), sceneName == "SampleScene" ? "01  /  ЗАВОД" : "02  /  ПОДВАЛ", eyebrow);
        GUI.Label(new Rect(objective.x + 13, objective.y + 32, 260, 39), sceneName == "SampleScene" ? "Найди ключи и вход в подвал." : "Найди ключ и путь наружу.", body);
        if (expanded)
        {
            Fill(new Rect(objective.x + 13, objective.y + 75, 260, 1), Edge);
            GUI.Label(new Rect(objective.x + 13, objective.y + 85, 260, 74), "WASD — движение · Shift — бег\nE — взаимодействие\nF — фонарь · R — батарейка\nSpace — прыжок", small);
            GUI.Label(new Rect(objective.x + 13, objective.y + 154, 260, 18), "F1 — скрыть подсказки", small);
        }
        else GUI.Label(new Rect(objective.x + 13, objective.y + 76, 260, 18), "F1 — подсказки", small);

        // Fixed, unobtrusive centre reticle; no map or through-wall markers.
        Fill(new Rect(w * .5f - 1, h * .5f - 1, 2, 2), new Color32(235, 224, 214, 180));
        string prompt;
        bool locked;
        if (view != null && InteractionHint.TryGetPrompt(view.transform.position, out prompt, out locked))
        {
            Rect r = new Rect((w - 348) * .5f, h * .5f + 42, 348, 47);
            Panel(r);
            if (locked)
            {
                GUI.Label(new Rect(r.x + 13, r.y + 14, 320, 26), prompt, body);
            }
            else
            {
                Rect k = new Rect(r.x + 10, r.y + 9, 29, 29);
                Fill(k, new Color32(71, 20, 25, 255));
                Border(k, Accent);
                GUI.Label(k, "E", centered);
                GUI.Label(new Rect(r.x + 51, r.y + 14, 286, 26), prompt, body);
            }
        }
    }

    private void DrawEnd(float w, float h, bool victory)
    {
        Backdrop(w, h);
        Rect r = new Rect((w - 500) * .5f, (h - 346) * .5f, 500, 346);
        Panel(r);
        GUI.Label(new Rect(r.x + 24, r.y + 20, 452, 22), victory ? "ДЕЛО ЗАКРЫТО  /  ВЫЖИВШИЙ" : "СИГНАЛ ПОТЕРЯН  /  КОНЕЦ", eyebrow);
        GUI.Label(new Rect(r.x + 10, r.y + 48, 480, 84), victory ? "ТЫ ВЫЖИЛ" : "ТЫ ПОГИБ", title);
        Fill(new Rect(r.x + 100, r.y + 145, 300, 1), Accent);
        GUI.Label(new Rect(r.x + 20, r.y + 155, 460, 45), victory ? "Ты нашёл выход из этого места." : "В темноте что-то всё ещё ждёт.", centered);
        if (GUI.Button(new Rect(r.x + 28, r.y + 213, 444, 43), victory ? "ГЛАВНОЕ МЕНЮ" : "ПОВТОРИТЬ УРОВЕНЬ", button))
        {
            if (victory) winScreen.RestartGame();
            else deathScreen.Restart();
        }
        if (GUI.Button(new Rect(r.x + 28, r.y + 266, 444, 38), victory ? "ВЫХОД ИЗ ИГРЫ" : "ГЛАВНОЕ МЕНЮ", secondary))
        {
            if (victory) winScreen.QuitGame();
            else ReturnToMenu();
        }
        GUI.Label(new Rect(r.x + 20, r.y + 316, 460, 18), "THE PATIENT", centered);
    }

    private static void ReturnToMenu()
    {
        Time.timeScale = 1f;
        if (PlayerInventory.Instance != null) PlayerInventory.Instance.ResetInventory();
        SceneManager.LoadScene("MainMenu");
    }

    private static void Quit()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
