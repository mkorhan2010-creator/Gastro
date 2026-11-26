using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class SauceMaster : MonoBehaviour
{
    public static SauceMaster Instance;

    public enum SauceMode { Dot, Line, None }
    public SauceMode currentMode = SauceMode.None;

    [Header("1. Nokta Modu Prefab'ı (Kubbe / Silindir)")]
    public GameObject sauceBlobPrefab;

    [Header("2. Çizgi Modu Prefab'ı (LineRenderer içeren boş obje)")]
    public GameObject sauceLinePrefab;

    [Header("Nokta Modu Ayarları")]
    public float initialScale = 0.02f;   // başlangıç çapı (metre)
    public float maxScale = 0.12f;       // en büyük çap
    public float growthRate = 0.08f;     // saniyede çap artışı (SauceCustomizer viskozite ile değiştirir)
    public float dotHeight = 0.002f;     // sos kalınlığı (scale.y)
    public float dotLift = 0.002f;       // pivot ortadaysa sosun tabağa gömülmemesi için yukarı kaldırma

    [Header("Çizgi Modu Ayarları")]
    public float dropIntervalDistance = 0.005f;
    public float lineWidth = 0.02f;
    public float lineLift = 0.0015f;

    bool isInputAllowed = false;
    Camera cam;

    // Tabaktaki her şey (yemek + sos) ve sadece soslar ayrı tutulur
    readonly List<GameObject> plateItems = new List<GameObject>();
    readonly List<GameObject> sauceItems = new List<GameObject>();
    readonly List<Material> spawnedMaterials = new List<Material>();

    // Nokta modu durumu
    GameObject currentDot;
    Vector3 dotCenter;

    // Çizgi modu durumu
    LineRenderer currentLine;
    Vector3 lastLinePos;

    // Diğer scriptler (ör. FoodPlacer) sos çizilirken kendi girdisini kapatsın diye
    public bool IsInputAllowed => isInputAllowed && currentMode != SauceMode.None;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (!IsInputAllowed) { ResetInputState(); return; }

        var plate = PlateSurface.Instance;
        if (plate == null || !plate.isSet) { ResetInputState(); return; }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        if (!ReadPointer(out Vector2 pos, out bool began)) { ResetInputState(); return; }

        // Nokta modunda parmak basılı tutuldukça sos büyür (parmak tabak dışına kaysa da)
        if (currentMode == SauceMode.Dot && !began)
        {
            GrowDot();
            return;
        }

        if (!plate.RaycastScreen(cam, pos, out Vector3 tablePoint))
        {
            FinishLine();
            return;
        }

        Vector3 p = new Vector3(tablePoint.x, plate.SurfaceY, tablePoint.z);
        float room = plate.MaxRadiusAt(p); // kenara kalan mesafe (0 = tabak dışı)

        if (currentMode == SauceMode.Dot)
        {
            StartDot(p, room);
        }
        else if (currentMode == SauceMode.Line)
        {
            // Sos çizgisinin yarı genişliği tabak dışına taşmasın
            if (room < lineWidth * 0.5f) { FinishLine(); return; }
            HandleLine(p, began);
        }
    }

    // Dokunma / fare girdisi. UI üzerindeyse ya da dokunma yoksa false döner.
    bool ReadPointer(out Vector2 pos, out bool began)
    {
        pos = Vector2.zero;
        began = false;
        var es = EventSystem.current;

        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) return false;
            if (es != null && es.IsPointerOverGameObject(t.fingerId)) return false;

            pos = t.position;
            began = t.phase == TouchPhase.Began;
            return true;
        }

        if (Input.GetMouseButton(0))
        {
            if (es != null && es.IsPointerOverGameObject()) return false;

            pos = Input.mousePosition;
            began = Input.GetMouseButtonDown(0);
            return true;
        }

        return false;
    }

    // --- NOKTA MODU ---
    void StartDot(Vector3 p, float room)
    {
        if (sauceBlobPrefab == null) return;
        if (room < 0.005f) return; // kenara çok yakın, sos taşar

        float startScale = Mathf.Min(initialScale, room * 2f);

        currentDot = Instantiate(sauceBlobPrefab, p + Vector3.up * dotLift, Quaternion.identity);
        currentDot.transform.localScale = new Vector3(startScale, dotHeight, startScale);
        dotCenter = p;

        ApplyMaterial(currentDot);
        plateItems.Add(currentDot);
        sauceItems.Add(currentDot);
    }

    void GrowDot()
    {
        if (currentDot == null) return;

        // Büyüme sınırı: ayar maksimumu ya da tabak kenarı (hangisi küçükse)
        float limit = Mathf.Min(maxScale, PlateSurface.Instance.MaxRadiusAt(dotCenter) * 2f);

        Vector3 s = currentDot.transform.localScale;
        if (s.x >= limit) return;

        float n = Mathf.MoveTowards(s.x, limit, growthRate * Time.deltaTime);
        currentDot.transform.localScale = new Vector3(n, s.y, n);
    }

    // --- ÇİZGİ MODU ---
    void HandleLine(Vector3 p, bool began)
    {
        Vector3 pos = p + Vector3.up * lineLift;

        if (began || currentLine == null)
        {
            FinishLine();
            if (sauceLinePrefab == null) return;

            // Euler(90,0,0): çizgi masaya yatık dursun (kameraya dönük bant gibi değil)
            GameObject obj = Instantiate(sauceLinePrefab, pos, Quaternion.Euler(90f, 0f, 0f));
            var lr = obj.GetComponent<LineRenderer>();
            if (lr == null) { Destroy(obj); return; }

            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.numCapVertices = 6;      // yuvarlak uçlar
            lr.numCornerVertices = 4;   // yumuşak dönüşler
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth;
            lr.positionCount = 1;
            lr.SetPosition(0, pos);

            ApplyMaterial(obj);
            plateItems.Add(obj);
            sauceItems.Add(obj);

            currentLine = lr;
            lastLinePos = pos;
            return;
        }

        if ((pos - lastLinePos).sqrMagnitude >= dropIntervalDistance * dropIntervalDistance)
        {
            currentLine.positionCount++;
            currentLine.SetPosition(currentLine.positionCount - 1, pos);
            lastLinePos = pos;
        }
    }

    void FinishLine()
    {
        // Sadece dokunup bırakılan çizgi tek nokta olur ve görünmez; küçük bir damla yap
        if (currentLine != null && currentLine.positionCount == 1)
        {
            currentLine.positionCount = 2;
            currentLine.SetPosition(1, currentLine.GetPosition(0) + Vector3.right * 0.0005f);
        }
        currentLine = null;
    }

    // --- MATERYAL: her sos kendi materyal kopyasını alır ---
    // Böylece renk değişince eski soslar etkilenmez ve proje dosyasındaki materyal bozulmaz.
    void ApplyMaterial(GameObject obj)
    {
        var cust = SauceCustomizer.Instance;
        if (cust == null || cust.sauceMaterial == null) return;

        Material m = new Material(cust.sauceMaterial);
        cust.ApplyTo(m);
        spawnedMaterials.Add(m);

        foreach (var r in obj.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = m;
    }

    // --- DIŞARIDAN YEMEK/NESNE EKLEME ---
    // Sahnede OLUŞMUŞ nesneyi (prefab asset'ini DEĞİL) ver.
    public void RegisterItemToPlate(GameObject item)
    {
        if (item != null && !plateItems.Contains(item))
            plateItems.Add(item);
    }

    // Son sosu geri al
    public void UndoLastSauce()
    {
        ResetInputState();
        for (int i = sauceItems.Count - 1; i >= 0; i--)
        {
            GameObject item = sauceItems[i];
            sauceItems.RemoveAt(i);
            if (item == null) continue;

            plateItems.Remove(item);
            Destroy(item);
            return;
        }
    }

    // Tabaktaki her şeyi temizle
    public void ClearPlate()
    {
        foreach (GameObject item in plateItems)
            if (item != null) Destroy(item);

        foreach (Material m in spawnedMaterials)
            if (m != null) Destroy(m);

        plateItems.Clear();
        sauceItems.Clear();
        spawnedMaterials.Clear();
        ResetInputState();
    }

    void ResetInputState()
    {
        FinishLine();
        currentDot = null;
    }

    // UI'dan çağrılır: 0 = Dot, 1 = Line, 2 = None
    public void SetSauceMode(int modeIndex)
    {
        currentMode = (SauceMode)modeIndex;
        isInputAllowed = true;
        ResetInputState();
    }

    public void CloseSaucePanel()
    {
        currentMode = SauceMode.None;
        isInputAllowed = false;
        ResetInputState();
    }
}