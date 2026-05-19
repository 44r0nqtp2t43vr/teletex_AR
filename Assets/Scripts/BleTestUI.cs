using UnityEngine;
using UnityEngine.Android;

public class BleTestUI : MonoBehaviour
{
    private const string BleScanPermission = "android.permission.BLUETOOTH_SCAN";
    private const string BleConnectPermission = "android.permission.BLUETOOTH_CONNECT";

    private void Start()
    {
        Debug.Log("[BLE UI] Script loaded");
    }

    public void ConnectRig()
    {
        Debug.Log("[BLE UI] ConnectRig pressed");
        Debug.Log("[BLE UI] HapticsManager instance = " + HapticsManager.Instance);

        if (HapticsManager.Instance == null)
        {
            Debug.LogError("[BLE UI] HapticsManager.Instance is null");
            return;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        bool hasScan = Permission.HasUserAuthorizedPermission(BleScanPermission);
        bool hasConnect = Permission.HasUserAuthorizedPermission(BleConnectPermission);

        Debug.Log($"[BLE UI] hasScan={hasScan}, hasConnect={hasConnect}");

        if (!hasScan || !hasConnect)
        {
            Debug.Log("[BLE UI] Requesting BLE permissions. Tap Connect again after allowing.");
            Permission.RequestUserPermission(BleScanPermission);
            Permission.RequestUserPermission(BleConnectPermission);
            return;
        }
#endif

        Debug.Log("[BLE UI] Calling HapticsManager.StartScanAndConnect()");
        HapticsManager.Instance.StartScanAndConnect();
    }

    public void SendTest()
    {
        Debug.Log("[BLE UI] SendTest pressed");
        Debug.Log("[BLE UI] HapticsManager instance = " + HapticsManager.Instance);

        if (HapticsManager.Instance == null)
        {
            Debug.LogError("[BLE UI] HapticsManager.Instance is null");
            return;
        }

        HapticsManager.Instance.SendTestPayload();
    }

    public void SendAllOn()
    {
        Debug.Log("[BLE UI] SendAllOn pressed");

        if (HapticsManager.Instance == null)
        {
            Debug.LogError("[BLE UI] HapticsManager.Instance is null");
            return;
        }

        HapticsManager.Instance.AllOn();
    }

    public void SendAllOff()
    {
        Debug.Log("[BLE UI] SendAllOff pressed");

        if (HapticsManager.Instance == null)
        {
            Debug.LogError("[BLE UI] HapticsManager.Instance is null");
            return;
        }

        HapticsManager.Instance.AllOff();
    }
}

//using UnityEngine;
//using UnityEngine.Android;

//public class BleTestUI : MonoBehaviour
//{
//    private const string BleScanPermission = "android.permission.BLUETOOTH_SCAN";
//    private const string BleConnectPermission = "android.permission.BLUETOOTH_CONNECT";

//    public void ConnectRig()
//    {
//        Debug.Log("[BLE UI] ConnectRig pressed");

//#if UNITY_ANDROID && !UNITY_EDITOR
//        bool hasScan = Permission.HasUserAuthorizedPermission(BleScanPermission);
//        bool hasConnect = Permission.HasUserAuthorizedPermission(BleConnectPermission);

//        Debug.Log($"[BLE UI] hasScan={hasScan}, hasConnect={hasConnect}");

//        if (!hasScan || !hasConnect)
//        {
//            Debug.Log("[BLE UI] Missing permissions");
//            Permission.RequestUserPermission(BleScanPermission);
//            Permission.RequestUserPermission(BleConnectPermission);
//            return;
//        }
//#endif

//        Debug.Log("[BLE UI] Calling HapticsManager.StartScanAndConnect()");
//        HapticsManager.Instance.StartScanAndConnect();
//    }

//    public void SendTest()
//    {
//        Debug.Log("[BLE UI] SendTest pressed");
//        HapticsManager.Instance.SendTestPayload();
//    }
//}