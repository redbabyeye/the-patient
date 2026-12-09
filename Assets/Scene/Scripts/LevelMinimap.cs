using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// A fixed-orientation plan of the existing scenes. Walls are sliced from
// their real level meshes at walking height; items are live scene objects.
public sealed class LevelMinimap : MonoBehaviour
{
    private static LevelMinimap instance;
    public static bool IsExpanded => instance != null && instance.expanded;

    private const int Resolution = 512;
    private const float SliceHeight = 3.2f;
    private static readonly Color Panel = new Color(0.035f, 0.055f, 0.065f, 0.96f);
    private static readonly Color KeyColor = new Color(1f, 0.77f, 0.25f);
    private static readonly Color BatteryColor = new Color(0.3f, 0.88f, 1f);
    private static readonly Color DoorColor = new Color(1f, 0.47f, 0.31f);
    private static readonly Color ExitColor = new Color(0.36f, 0.95f, 0.59f);
    private static readonly Color PlayerColor = new Color(0.96f, 1f, 1f);

    private enum Kind { Key, Battery, Door, Exit }

    private sealed class Marker
    {
        public MonoBehaviour target;
        public string label;
        public Kind kind;
        public Vector3 initialPosition;
        public bool Alive => target != null && target.isActiveAndEnabled;
        public bool VisibleOnMap => Alive && (!(target is Test door) || !door.IsOpen);
        public Vector3 Position => kind == Kind.Door || kind == Kind.Exit
            ? initialPosition : target.transform.position;
    }

    private readonly List<Marker> markers = new List<Marker>();
    private readonly RaycastHit[] visibilityHits = new RaycastHit[24];
    private Transform player;
    private Camera playerCamera;
    private Texture2D plan;
    private Rect worldRect;
    private bool gameplayScene;
    private bool expanded;
    private bool firstLevel;
    private GUIStyle title, small, hintText;
    private Texture2D playerArrow;
    private int arrowHeading = -1;
    private const int ArrowSize = 24;
    private const int ArrowSteps = 72;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance == null)
            new GameObject("LevelMinimap").AddComponent<LevelMinimap>();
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
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        ReleasePlan();
        if (playerArrow != null) Destroy(playerArrow);
        instance = null;
    }

    private void ReleasePlan()
    {
        if (plan != null) Destroy(plan);
        plan = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ReleasePlan();
        markers.Clear();
        player = null;
        playerCamera = null;
        expanded = false;
        firstLevel = scene.name == "SampleScene";
        gameplayScene = firstLevel || scene.name == "Level2";
        if (!gameplayScene) return;

        FindPlayer();
        CollectMarkers();
        BuildPlan();
    }

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        player = playerObject != null ? playerObject.transform : null;
        playerCamera = Camera.main;
    }

    private void CollectMarkers()
    {
        foreach (KeysPickUp key in FindObjectsOfType<KeysPickUp>())
        {
            string label = !firstLevel ? "K1"
                : key.name.EndsWith("(1)") ? "K2"
                : key.name.EndsWith("(2)") ? "K3" : "K1";
            AddMarker(key, label, Kind.Key);
        }

        foreach (BatteryPickUp battery in FindObjectsOfType<BatteryPickUp>())
        {
            string label = !firstLevel ? "B1"
                : battery.name.EndsWith("(1)") ? "B2"
                : battery.name.EndsWith("(2)") ? "B3"
                : battery.name.EndsWith("(3)") ? "B4" : "B1";
            AddMarker(battery, label, Kind.Battery);
        }

        foreach (Test door in FindObjectsOfType<Test>())
            AddMarker(door, firstLevel && door.transform.position.z > 80f ? "D2" : "D1", Kind.Door);
        foreach (NextScene exit in FindObjectsOfType<NextScene>())
            AddMarker(exit, "X", Kind.Exit);
        foreach (OpenWinScreen exit in FindObjectsOfType<OpenWinScreen>())
            AddMarker(exit, "X", Kind.Exit);
    }

    private void AddMarker(MonoBehaviour target, string label, Kind kind)
    {
        if (target != null && target.isActiveAndEnabled)
            markers.Add(new Marker { target = target, label = label, kind = kind, initialPosition = target.transform.position });
    }

    private void BuildPlan()
    {
        // The project uses ProBuilder-generated Cube mesh colliders for its
        // architecture. Ignore furniture, enemies, ceiling and floor meshes.
        List<MeshCollider> walls = new List<MeshCollider>();
        List<MeshCollider> floors = new List<MeshCollider>();
        Vector2 min = firstLevel ? new Vector2(60f, 5f) : new Vector2(6.32f, 47.18f);
        Vector2 max = min;
        foreach (MeshCollider collider in FindObjectsOfType<MeshCollider>())
        {
            if (!collider.enabled || collider.isTrigger || collider.sharedMesh == null
                || !collider.name.StartsWith("Cube", StringComparison.Ordinal)) continue;

            Bounds b = collider.bounds;
            // Both gameplay scenes have floor surfaces around world Y=0.
            // Include the actual floor mesh, not just wall extents, so empty
            // outside space is distinguishable from playable corridors.
            bool floor = b.max.y >= -0.25f && b.max.y <= 1.5f;
            bool wall = b.min.y < SliceHeight && b.max.y > SliceHeight && b.size.y >= 2f;
            if (!floor && !wall) continue;

            if (floor) floors.Add(collider);
            if (wall) walls.Add(collider);
            Include(ref min, ref max, b.min);
            Include(ref min, ref max, b.max);
        }

        if (player != null) Include(ref min, ref max, player.position);
        foreach (Marker marker in markers)
            if (marker.Alive) Include(ref min, ref max, marker.Position);

        float span = Mathf.Max(30f, Mathf.Max(max.x - min.x, max.y - min.y) + 10f);
        Vector2 center = (min + max) * 0.5f;
        worldRect = new Rect(center.x - span * 0.5f, center.y - span * 0.5f, span, span);

        Color32[] pixels = new Color32[Resolution * Resolution];
        Color32 background = new Color32(8, 15, 19, 255);
        Color32 floorColor = new Color32(33, 48, 54, 255);
        Color32 wallColor = new Color32(145, 169, 171, 255);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = background;

        foreach (MeshCollider collider in floors)
            DrawFloor(collider, pixels, floorColor);

        foreach (MeshCollider collider in walls)
        {
            if (!SliceMesh(collider, pixels, wallColor))
                DrawBounds(collider.bounds, pixels, wallColor);
        }

        plan = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
        plan.name = "The Patient - Floor Plan";
        plan.filterMode = FilterMode.Bilinear;
        plan.wrapMode = TextureWrapMode.Clamp;
        plan.SetPixels32(pixels);
        plan.Apply(false, true);
    }

    private static void Include(ref Vector2 min, ref Vector2 max, Vector3 p)
    {
        Vector2 v = new Vector2(p.x, p.z);
        min = Vector2.Min(min, v);
        max = Vector2.Max(max, v);
    }

    private void DrawFloor(MeshCollider collider, Color32[] pixels, Color32 color)
    {
        Mesh mesh = collider.sharedMesh;
        if (mesh == null || !mesh.isReadable) return;
        try
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            float top = collider.bounds.max.y;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = collider.transform.TransformPoint(vertices[i]);
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                if (Mathf.Abs(a.y - top) > 0.12f || Mathf.Abs(b.y - top) > 0.12f
                    || Mathf.Abs(c.y - top) > 0.12f) continue;
                RasterTriangle(Pixel(a), Pixel(b), Pixel(c), pixels, color);
            }
        }
        catch (UnityException)
        {
            // Keep unknown floor geometry dark rather than inventing walkable space.
        }
    }

    private Vector2 Pixel(Vector3 point)
    {
        return new Vector2(
            Mathf.InverseLerp(worldRect.xMin, worldRect.xMax, point.x) * (Resolution - 1),
            Mathf.InverseLerp(worldRect.yMin, worldRect.yMax, point.z) * (Resolution - 1));
    }

    private static float Edge(Vector2 a, Vector2 b, Vector2 p)
    {
        return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }

    private static void RasterTriangle(Vector2 a, Vector2 b, Vector2 c, Color32[] pixels, Color32 color)
    {
        float area = Edge(a, b, c);
        if (Mathf.Abs(area) < 0.001f) return;
        int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)), 0, Resolution - 1);
        int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)), 0, Resolution - 1);
        int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)), 0, Resolution - 1);
        int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)), 0, Resolution - 1);
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 p = new Vector2(x, y);
                float e1 = Edge(a, b, p), e2 = Edge(b, c, p), e3 = Edge(c, a, p);
                bool negative = e1 < -0.001f || e2 < -0.001f || e3 < -0.001f;
                bool positive = e1 > 0.001f || e2 > 0.001f || e3 > 0.001f;
                if (!(negative && positive)) pixels[y * Resolution + x] = color;
            }
        }
    }

    private bool SliceMesh(MeshCollider collider, Color32[] pixels, Color32 color)
    {
        Mesh mesh = collider.sharedMesh;
        if (mesh == null || !mesh.isReadable) return false;

        try
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            if (vertices.Length == 0 || triangles.Length == 0) return false;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = collider.transform.TransformPoint(vertices[i]);

            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                Vector3 p, q, r;
                bool ab = CrossesSlice(a, b, out p);
                bool bc = CrossesSlice(b, c, out q);
                bool ca = CrossesSlice(c, a, out r);
                if (ab && bc) RasterLine(p, q, pixels, color);
                else if (bc && ca) RasterLine(q, r, pixels, color);
                else if (ca && ab) RasterLine(r, p, pixels, color);
            }

            return true;
        }
        catch (UnityException)
        {
            // Imported meshes can disable CPU access; keep an approximate outline.
            return false;
        }
    }

    private static bool CrossesSlice(Vector3 a, Vector3 b, out Vector3 p)
    {
        p = Vector3.zero;
        if ((a.y < SliceHeight) == (b.y < SliceHeight)) return false;
        float t = (SliceHeight - a.y) / (b.y - a.y);
        p = Vector3.LerpUnclamped(a, b, t);
        return true;
    }

    private void DrawBounds(Bounds b, Color32[] pixels, Color32 color)
    {
        Vector3 a = new Vector3(b.min.x, SliceHeight, b.min.z);
        Vector3 c = new Vector3(b.max.x, SliceHeight, b.max.z);
        Vector3 p = new Vector3(c.x, SliceHeight, a.z);
        Vector3 q = new Vector3(a.x, SliceHeight, c.z);
        RasterLine(a, p, pixels, color);
        RasterLine(p, c, pixels, color);
        RasterLine(c, q, pixels, color);
        RasterLine(q, a, pixels, color);
    }

    private void RasterLine(Vector3 a, Vector3 b, Color32[] pixels, Color32 color)
    {
        int ax = Mathf.RoundToInt(Mathf.InverseLerp(worldRect.xMin, worldRect.xMax, a.x) * (Resolution - 1));
        int ay = Mathf.RoundToInt(Mathf.InverseLerp(worldRect.yMin, worldRect.yMax, a.z) * (Resolution - 1));
        int bx = Mathf.RoundToInt(Mathf.InverseLerp(worldRect.xMin, worldRect.xMax, b.x) * (Resolution - 1));
        int by = Mathf.RoundToInt(Mathf.InverseLerp(worldRect.yMin, worldRect.yMax, b.z) * (Resolution - 1));
        int dx = Mathf.Abs(bx - ax), sx = ax < bx ? 1 : -1;
        int dy = -Mathf.Abs(by - ay), sy = ay < by ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            SetPixel(ax, ay, pixels, color);
            SetPixel(ax + 1, ay, pixels, color);
            SetPixel(ax, ay + 1, pixels, color);
            if (ax == bx && ay == by) break;
            int twice = 2 * err;
            if (twice >= dy) { err += dy; ax += sx; }
            if (twice <= dx) { err += dx; ay += sy; }
        }
    }

    private static void SetPixel(int x, int y, Color32[] pixels, Color32 color)
    {
        if (x >= 0 && x < Resolution && y >= 0 && y < Resolution)
            pixels[y * Resolution + x] = color;
    }

    private bool CanShow => gameplayScene && Time.timeScale > 0f
        && Cursor.lockState == CursorLockMode.Locked;

    private void Update()
    {
        if (!CanShow) return;
        if (player == null || playerCamera == null) FindPlayer();
        if (Input.GetKeyDown(KeyCode.M)) expanded = !expanded;
    }

    private void OnGUI()
    {
        if (!CanShow || plan == null || Event.current.type != EventType.Repaint) return;
        EnsureStyles();

        Matrix4x4 oldMatrix = GUI.matrix;
        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;
        float scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        try
        {
            GUI.depth = -1100;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.color = Color.white;
            if (expanded) DrawLargeMap(width, height);
            else
            {
                DrawNearbyHints(scale);
                DrawSmallMap(width, height);
            }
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
        if (title != null) return;
        title = Style(16, PlayerColor, true);
        small = Style(12, new Color(0.78f, 0.85f, 0.85f), false);
        hintText = Style(15, Color.white, true);
        hintText.alignment = TextAnchor.MiddleCenter;
    }

    private static GUIStyle Style(int size, Color color, bool bold)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        style.normal.textColor = color;
        style.padding = new RectOffset(0, 0, 0, 0);
        return style;
    }

    private static void Fill(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawSmallMap(float width, float height)
    {
        const float side = 192f;
        float x = width - side - 42f;
        float y = height - side - 85f;
        Fill(new Rect(x, y, side + 20, side + 69), Panel);
        GUI.Label(new Rect(x + 10, y + 6, side, 22), "КАРТА  /  M", title);
        DrawPlan(new Rect(x + 10, y + 30, side, side));
        Legend(x + 10, y + side + 34, KeyColor, "Ключ");
        Legend(x + 91, y + side + 34, BatteryColor, "Батарейка");
        Legend(x + 10, y + side + 49, DoorColor, "Закрыта");
        Legend(x + 91, y + side + 49, ExitColor, "Выход");
    }

    private void DrawLargeMap(float width, float height)
    {
        const float side = 422f;
        const float panelWidth = 686f;
        const float panelHeight = 486f;
        float x = (width - panelWidth) * 0.5f;
        float y = (height - panelHeight) * 0.5f;
        Fill(new Rect(x, y, panelWidth, panelHeight), Panel);
        GUI.Label(new Rect(x + 14, y + 9, panelWidth - 28, 24),
            firstLevel ? "КАРТА 01 / ЗАВОД" : "КАРТА 02 / ПОДВАЛ", title);
        DrawPlan(new Rect(x + 14, y + 40, side, side));

        float left = x + side + 28;
        GUI.Label(new Rect(left, y + 42, 220, 22), "ОБОЗНАЧЕНИЯ", title);
        Legend(left, y + 75, KeyColor, "Ключ");
        Legend(left, y + 100, BatteryColor, "Батарейка");
        Legend(left, y + 125, DoorColor, "Закрытая дверь");
        Legend(left, y + 150, ExitColor, "Выход");
        Legend(left, y + 175, PlayerColor, "Ты / направление");
        GUI.Label(new Rect(left, y + 210, 218, 18), "Вверх карты: +Z", small);
        GUI.Label(new Rect(left, y + 230, 218, 18), "Вправо карты: +X", small);

        if (player != null)
        {
            Vector3 p = player.position;
            GUI.Label(new Rect(left, y + 259, 218, 20),
                "X: " + p.x.ToString("0.0") + "   Z: " + p.z.ToString("0.0"), title);
            Marker nearest = NearestPickup();
            if (nearest != null)
            {
                float distance = Vector3.Distance(p, nearest.Position);
                GUI.Label(new Rect(left, y + 290, 218, 18),
                    "Ближайший: " + (nearest.kind == Kind.Key ? "ключ" : "батарейка"), small);
                GUI.Label(new Rect(left, y + 309, 218, 18),
                    "По прямой: " + Mathf.RoundToInt(distance) + " ед.", small);
            }
        }

        GUI.Label(new Rect(left, y + 365, 218, 18), "Карта не останавливает игру.", small);
        GUI.Label(new Rect(left, y + 391, 218, 20), "M — свернуть карту", title);
        GUI.Label(new Rect(left, y + 418, 218, 18), "F1 — управление и советы", small);
    }

    private Marker NearestPickup()
    {
        Marker nearest = null;
        float distance = float.PositiveInfinity;
        foreach (Marker marker in markers)
        {
            if (!marker.Alive || (marker.kind != Kind.Key && marker.kind != Kind.Battery)) continue;
            float sqr = (player.position - marker.Position).sqrMagnitude;
            if (sqr < distance) { distance = sqr; nearest = marker; }
        }
        return nearest;
    }

    private void Legend(float x, float y, Color color, string label)
    {
        Fill(new Rect(x, y + 5, 10, 10), color);
        GUI.Label(new Rect(x + 18, y, 218, 21), label, small);
    }

    private static Color MarkerColor(Kind kind)
    {
        switch (kind)
        {
            case Kind.Key: return KeyColor;
            case Kind.Battery: return BatteryColor;
            case Kind.Door: return DoorColor;
            default: return ExitColor;
        }
    }

    private Vector2 Project(Vector3 p, Rect map)
    {
        float u = Mathf.InverseLerp(worldRect.xMin, worldRect.xMax, p.x);
        float v = Mathf.InverseLerp(worldRect.yMin, worldRect.yMax, p.z);
        return new Vector2(map.x + u * map.width, map.y + (1f - v) * map.height);
    }

    private void DrawPlan(Rect map)
    {
        GUI.DrawTexture(map, plan, ScaleMode.StretchToFill);
        float markerSize = expanded ? 9f : 7f;
        foreach (Marker marker in markers)
        {
            if (!marker.VisibleOnMap) continue;
            Vector2 point = Project(marker.Position, map);
            DrawMapMarker(map, point, markerSize, MarkerColor(marker.kind));
        }

        if (player == null) return;

        // A pre-rasterized icon avoids RotateAroundPivot interacting with the
        // scaled IMGUI matrix. Its centre never moves when the camera rotates.
        Vector2 center = Project(player.position, map);
        float iconSize = expanded ? 19f : 15f;
        float half = iconSize * 0.5f;
        center.x = Mathf.Clamp(center.x, map.xMin + half, map.xMax - half);
        center.y = Mathf.Clamp(center.y, map.yMin + half, map.yMax - half);
        Transform view = playerCamera != null ? playerCamera.transform : player;
        int heading = Mathf.RoundToInt(view.eulerAngles.y / 360f * ArrowSteps) % ArrowSteps;
        UpdateArrow(heading);
        GUI.DrawTexture(new Rect(center.x - half, center.y - half, iconSize, iconSize),
            playerArrow, ScaleMode.StretchToFill, true);
    }

    private static void DrawMapMarker(Rect map, Vector2 point, float size, Color color)
    {
        float half = size * 0.5f;
        point.x = Mathf.Clamp(point.x, map.xMin + half + 1f, map.xMax - half - 1f);
        point.y = Mathf.Clamp(point.y, map.yMin + half + 1f, map.yMax - half - 1f);
        Fill(new Rect(point.x - half - 1f, point.y - half - 1f, size + 2f, size + 2f),
            new Color(0.02f, 0.035f, 0.04f, 1f));
        Fill(new Rect(point.x - half, point.y - half, size, size), color);
    }

    private void UpdateArrow(int heading)
    {
        if (playerArrow == null)
        {
            playerArrow = new Texture2D(ArrowSize, ArrowSize, TextureFormat.RGBA32, false);
            playerArrow.name = "Minimap player arrow";
            playerArrow.filterMode = FilterMode.Bilinear;
            playerArrow.wrapMode = TextureWrapMode.Clamp;
            arrowHeading = -1;
        }

        if (arrowHeading == heading) return;
        arrowHeading = heading;

        float angle = heading * (Mathf.PI * 2f / ArrowSteps);
        // Texture Y increases upward; +Z on the map is up.
        Vector2 forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        Vector2 right = new Vector2(forward.y, -forward.x);
        Color32[] pixels = new Color32[ArrowSize * ArrowSize];
        float center = (ArrowSize - 1) * 0.5f;

        for (int y = 0; y < ArrowSize; y++)
        {
            for (int x = 0; x < ArrowSize; x++)
            {
                Vector2 offset = new Vector2(x - center, y - center);
                float longitudinal = Vector2.Dot(offset, forward);
                float lateral = Mathf.Abs(Vector2.Dot(offset, right));
                float outlineWidth = (9f - longitudinal) * 0.48f;
                bool outline = longitudinal >= -7f && longitudinal <= 9f
                    && lateral <= outlineWidth;
                float innerWidth = (7f - longitudinal) * 0.43f;
                bool inner = longitudinal >= -5f && longitudinal <= 7f
                    && lateral <= innerWidth;

                if (inner) pixels[y * ArrowSize + x] = new Color32(245, 255, 255, 255);
                else if (outline) pixels[y * ArrowSize + x] = new Color32(7, 12, 14, 255);
            }
        }

        playerArrow.SetPixels32(pixels);
        playerArrow.Apply(false, false);
    }

    private void DrawNearbyHints(float scale)
    {
        if (playerCamera == null || player == null) return;
        foreach (Marker marker in markers)
        {
            if (!marker.Alive || (marker.kind != Kind.Key && marker.kind != Kind.Battery)) continue;

            Vector3 position = marker.Position + Vector3.up * 0.45f;
            Vector3 delta = position - playerCamera.transform.position;
            float distance = delta.magnitude;
            if (distance > 12f || distance < 0.1f) continue;
            Vector3 screen = playerCamera.WorldToScreenPoint(position);
            if (screen.z <= 0f || screen.x < 0f || screen.x > Screen.width
                || screen.y < 0f || screen.y > Screen.height) continue;
            if (!Visible(marker, delta, distance)) continue;

            Vector2 point = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            string label = marker.kind == Kind.Key ? "Ключ" : "Батарейка";
            Rect rect = new Rect(point.x - 65f, point.y - 28f, 130f, 23f);
            Fill(rect, Panel);
            hintText.normal.textColor = MarkerColor(marker.kind);
            GUI.Label(rect, label, hintText);
        }
    }

    private bool Visible(Marker marker, Vector3 delta, float distance)
    {
        int count = Physics.RaycastNonAlloc(playerCamera.transform.position, delta / distance,
            visibilityHits, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform hit = visibilityHits[i].transform;
            if (hit == null || hit == player || hit.IsChildOf(player)
                || hit == marker.target.transform || hit.IsChildOf(marker.target.transform)
                || marker.target.transform.IsChildOf(hit)) continue;
            return false;
        }
        return count < visibilityHits.Length;
    }
}
