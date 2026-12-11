using UnityEngine;

/// <summary>Mobile UI stays enabled in the editor so touch controls can be tested.</summary>
public class ShowHideMobileUI : MonoBehaviour
{
    [SerializeField] private GameObject MobileUI;
    [SerializeField] private GameObject PcConcoleUI;

    private void Start()
    {
        if (MobileUI != null)
            MobileUI.SetActive(true);
        if (PcConcoleUI != null)
            PcConcoleUI.SetActive(false);
    }
}
