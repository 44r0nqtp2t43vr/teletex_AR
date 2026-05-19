using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimpleInventoryToggle : MonoBehaviour
{
    [Header("UI References")]
    public GameObject inventoryPanel;

    [Header("API Integration")]
    public TextileInventoryLoader inventoryLoader;

    public void OpenOrClose()
    {
        if (inventoryPanel != null)
        {
            bool isActive = !inventoryPanel.activeSelf;
            inventoryPanel.SetActive(isActive);

            if (isActive && inventoryLoader != null)
            {
                inventoryLoader.LoadIfNeeded();
            }
        }
    }
}

//    public void OpenOrClose()
//    {
//        // If it's active, turn it off. If it's off, turn it on.
//        if (inventoryPanel != null)
//        {
//            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
//        }
//    }
//}