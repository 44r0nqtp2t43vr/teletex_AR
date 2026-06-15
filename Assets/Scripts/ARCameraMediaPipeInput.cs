using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class ARCameraMediaPipeInput : MonoBehaviour
{
    [SerializeField] private ARCameraManager arCameraManager;

    private void OnEnable()
    {
        if (arCameraManager != null)
            arCameraManager.frameReceived += OnCameraFrameReceived;
    }

    private void OnDisable()
    {
        if (arCameraManager != null)
            arCameraManager.frameReceived -= OnCameraFrameReceived;
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        Debug.Log("AR camera frame received");
    }
}