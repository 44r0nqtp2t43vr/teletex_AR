using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class FabricSelector : MonoBehaviour
{
    public GameObject leatherUIOverlay;
    //public TextMeshProUGUI statusText;
    public GameObject modelCam;

    public void SelectLeather()
    {
        bool isActive = leatherUIOverlay.activeSelf;

        // Flip the state
        leatherUIOverlay.SetActive(!isActive);
        if (modelCam != null) modelCam.SetActive(!isActive);

    }
}
// get some sleep sof omg
//using UnityEngine;

//public class FabricSelector : MonoBehaviour
//{
//    public GameObject leatherUIOverlay; // The RawImage showing the Render Texture
//    public GameObject modelCam;

//    [Header("Fabric Models")]
//    public GameObject leatherModel;
//    public GameObject satinModel;

//    // This is the new "Universal" function for your buttons
//    public void OnFabricSelected(string fabricName)
//    {
//        // 1. Ensure the UI and Camera are actually ON
//        leatherUIOverlay.SetActive(true);
//        if (modelCam != null) modelCam.SetActive(true);

//        // 2. The Switch Logic
//        if (fabricName == "Leather")
//        {
//            leatherModel.SetActive(true);
//            satinModel.SetActive(false);
//            // Rough Haptic (Intensity 192)
//            FindObjectOfType<WiredHapticBridge>().SendHapticWired(192, 0, 0, 192);
//        }
//        else if (fabricName == "Satin")
//        {
//            leatherModel.SetActive(false);
//            satinModel.SetActive(true);
//            // Smooth Haptic (Intensity 64)
//            FindObjectOfType<WiredHapticBridge>().SendHapticWired(64, 0, 0, 64);
//        }
//    }
//}