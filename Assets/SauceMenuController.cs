using UnityEngine;
using UnityEngine.UI;

public class SauceMenuController : MonoBehaviour
{
    [Header("UI Panelleri ve Bileşenler")]
    public GameObject sauceSettingsPanel; // Sağ üstteki ana panel
    public Image colorPreviewImage;

    void Start()
    {
        // Oyun başladığında panel kapalı başlasın
        if (sauceSettingsPanel != null)
        {
            sauceSettingsPanel.SetActive(false);
        }
    }

    // --- PANELİ AÇIP KAPATMA (TOGGLE) ---
    public void ToggleSauceMenu()
    {
        if (sauceSettingsPanel != null)
        {
            bool isActive = sauceSettingsPanel.activeSelf;
            sauceSettingsPanel.SetActive(!isActive);

            // Eğer panel kapatıldıysa, SauceMaster'daki sos modunu da tamamen sıfırla/kapat
            if (isActive && SauceMaster.Instance != null)
            {
                SauceMaster.Instance.CloseSaucePanel();
            }
        }
    }

    // --- NOKTA MODU SEÇİMİ ---
    public void SelectDotMode()
    {
        if (SauceMaster.Instance != null)
        {
            SauceMaster.Instance.SetSauceMode(0); // 0 = Dot
        }
    }

    // --- ÇİZGİ / SIKMA MODU SEÇİMİ ---
    public void SelectLineMode()
    {
        if (SauceMaster.Instance != null)
        {
            SauceMaster.Instance.SetSauceMode(1); // 1 = Line
        }
    }

    // --- RENK DEĞİŞTİRME ---
    public void ChangeSauceColor(Color newColor)
    {
        if (colorPreviewImage != null)
            colorPreviewImage.color = newColor;

        if (SauceCustomizer.Instance != null)
        {
            SauceCustomizer.Instance.SetSauceColor(newColor);
        }
    }
}