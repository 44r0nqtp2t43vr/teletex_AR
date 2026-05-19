using UnityEngine;
using TMPro;

public class IPConfigUI : MonoBehaviour
{
    public GameObject windowPanel;
    public TMP_InputField ipInputField;

    public void OpenWindow()
    {
        windowPanel.SetActive(true);
        ipInputField.text = NetworkConfig.BaseIP; // Show current IP
    }

    public void SaveAndClose()
    {
        NetworkConfig.BaseIP = ipInputField.text;
        windowPanel.SetActive(false);

        // Notify other scripts to refresh their connection
        EventManager.TriggerIPChanged();
    }

    public void CloseWindow()
    {
        windowPanel.SetActive(false);
    }
}