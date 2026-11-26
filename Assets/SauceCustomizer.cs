using UnityEngine;

public class SauceCustomizer : MonoBehaviour
{
    public static SauceCustomizer Instance;

    [Header("Temel Sos Materyali (çalışma anında DEĞİŞTİRİLMEZ, sadece kopyalanır)")]
    public Material sauceMaterial; // URP Lit. Saydamlık için Surface Type = Transparent olmalı

    [Header("Varsayılan Değerler")]
    public Color sauceColor = new Color(0.8f, 0.1f, 0.1f, 0.9f); // Ketçap kırmızısı
    [Range(0f, 1f)] public float smoothness = 0.6f;

    void Awake()
    {
        Instance = this;
    }

    // SauceMaster her yeni sos oluştururken kendi materyal kopyasına bu değerleri uygular.
    public void ApplyTo(Material m)
    {
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", sauceColor); // URP
        if (m.HasProperty("_Color")) m.SetColor("_Color", sauceColor);         // Built-in
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
    }

    // --- UI (Slider / Buton) olaylarından çağrılır; isimler eskisiyle aynı ---

    // 0 = tam şeffaf, 1 = tam opak
    public void UpdateOpacity(float value)
    {
        sauceColor.a = value;
    }

    public void UpdateSmoothness(float value)
    {
        smoothness = value;
    }

    // Renk değişince mevcut saydamlık korunur
    public void SetSauceColor(Color newColor)
    {
        newColor.a = sauceColor.a;
        sauceColor = newColor;
    }

    // Değer arttıkça sos daha yavaş yayılır (nokta modu)
    public void UpdateViscosity(float value)
    {
        if (SauceMaster.Instance != null)
            SauceMaster.Instance.growthRate = Mathf.Lerp(0.12f, 0.02f, value);
    }
}