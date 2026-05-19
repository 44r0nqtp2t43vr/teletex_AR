using UnityEngine;

public class BleHapticsTransport
{
    private AndroidJavaObject bleManager;

    public void Initialize()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            Debug.Log("[BLE] Initialize begin");

            using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

            bleManager = new AndroidJavaObject("com.teletex.ble.BleManager", activity);
            bleManager.Call("initialize");

            Debug.Log("[BLE] Java BleManager initialized");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[BLE] Initialize failed: " + e);
        }
#else
        Debug.Log("[BLE] Not running on Android device");
#endif
    }

    public void StartScan()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (bleManager == null)
            {
                Debug.LogError("[BLE] StartScan failed: bleManager is null");
                return;
            }

            Debug.Log("[BLE] Calling Java startScan()");
            bleManager.Call("startScan");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[BLE] StartScan exception: " + e);
        }
#endif
    }

    public void WriteString(string command)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (bleManager == null)
            {
                Debug.LogError("[BLE] WriteString failed: bleManager is null");
                return;
            }

            Debug.Log("[BLE] Calling Java writeCommand(): " + command);
            bleManager.Call("writeCommand", command);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[BLE] WriteString exception: " + e);
        }
#endif
    }
}