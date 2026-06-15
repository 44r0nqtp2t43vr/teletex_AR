using UnityEngine;
using TMPro;
using System.Collections;

public class HapticsManager : MonoBehaviour
{
    public static HapticsManager Instance;

    [SerializeField] private TMP_Text statusText;

    private BleHapticsTransport ble;
    private bool initialized;

    private void Awake()
    {
        Debug.Log("[HapticsManager] Awake");

        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);

        ble = new BleHapticsTransport();
        ble.Initialize();
        initialized = true;
        SetStatus("Initialized");
    }

    public void StartScanAndConnect()
    {
        Debug.Log("[HapticsManager] StartScanAndConnect called");

        if (!initialized)
        {
            Debug.LogError("[HapticsManager] Not initialized");
            return;
        }

        if (ble == null)
        {
            Debug.LogError("[HapticsManager] BLE transport is null");
            return;
        }

        ble.StartScan();
        SetStatus("Scanning...");
    }

    public void SendCells(int l0, int l1, int r0, int r1)
    {
        l0 = Mathf.Clamp(l0, 0, 255);
        l1 = Mathf.Clamp(l1, 0, 255);
        r0 = Mathf.Clamp(r0, 0, 255);
        r1 = Mathf.Clamp(r1, 0, 255);

        string command = $"<{l0:000}{l1:000} {r0:000}{r1:000}>";
        Debug.Log("[HAPTICS] Sending command: " + command);
        SendCommandString(command);
    }

    public void SendTestPayload()
    {
        SendCommandString("<255000 000255>");
    }

    public void SendCommandString(string command)
    {
        if (!initialized)
        {
            Debug.LogError("[HapticsManager] Cannot send command, not initialized.");
            return;
        }

        if (ble == null)
        {
            Debug.LogError("[HapticsManager] BLE transport is null.");
            return;
        }

        if (ble != null)
        {
            ble.WriteString(command);
        }
        else
        {
            Debug.Log("[ArHand][HAPTICS] Simulated send only: " + command);
        }
        SetStatus("Sent: " + command);
    }

    public void AllOff()
    {
        SendCells(0, 0, 0, 0);
    }

    public void AllOn()
    {
        SendCells(255, 255, 255, 255);
    }

    public void OnBleEvent(string message)
    {
        Debug.Log("[BLE EVENT] " + message);
        SetStatus(message);
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }

    private void OnApplicationQuit()
    {
        if (initialized)
        {
            AllOff();
        }
    }

    public void RunHardwareTest()
    {
        StartCoroutine(HardwareTestSequence());
    }

    private IEnumerator HardwareTestSequence()
    {
        Debug.Log("[ARHand][Test] Starting hardware test sequence...");

        Debug.Log("[ARHand][Test] Step 1 — Index LEFT (A0=255)");
        SendCells(255, 0, 0, 0);
        yield return new WaitForSeconds(3f);

        Debug.Log("[ARHand][Test] Step 2 — Index RIGHT (A1=255)");
        SendCells(0, 255, 0, 0);
        yield return new WaitForSeconds(3f);

        Debug.Log("[ARHand][Test] Step 3 — Middle LEFT (r0=255)");
        SendCells(0, 0, 255, 0);
        yield return new WaitForSeconds(3f);

        Debug.Log("[ARHand][Test] Step 4 — Middle RIGHT (r1=255)");
        SendCells(0, 0, 0, 255);
        yield return new WaitForSeconds(3f);

        Debug.Log("[ARHand][Test] All off — test complete.");
        AllOff();
    }
}


//using UnityEngine;
//using TMPro;

//public class HapticsManager : MonoBehaviour
//{
//    public static HapticsManager Instance;

//    [SerializeField] private TMP_Text statusText;

//    private BleHapticsTransport ble;
//    private bool initialized;

//    private void Awake()
//    {
//        Debug.Log("[HapticsManager] Awake");

//        if (Instance == null)
//        {
//            Instance = this;
//        }
//        else
//        {
//            Destroy(gameObject);
//            return;
//        }

//        DontDestroyOnLoad(gameObject);

//        ble = new BleHapticsTransport();
//        ble.Initialize();
//        initialized = true;
//        SetStatus("Initialized");
//    }

//    public void StartScanAndConnect()
//    {
//        Debug.Log("[HapticsManager] StartScanAndConnect called");

//        if (!initialized)
//        {
//            Debug.LogError("[HapticsManager] Not initialized");
//            return;
//        }

//        ble.StartScan();
//        SetStatus("Scanning...");
//    }

//    public void SendCells(int l0, int l1, int r0, int r1)
//    {
//        l0 = Mathf.Clamp(l0, 0, 255);
//        l1 = Mathf.Clamp(l1, 0, 255);
//        r0 = Mathf.Clamp(r0, 0, 255);
//        r1 = Mathf.Clamp(r1, 0, 255);

//        string command = $"<{l0:000}{l1:000} {r0:000}{r1:000}>";
//        Debug.Log("[HAPTICS] Sending command: " + command);
//        SendCommandString(command);
//    }

//    public void SendTestPayload()
//    {
//        SendCommandString("<255000 000255>");
//    }

//    public void SendCommandString(string command)
//    {
//        if (!initialized)
//        {
//            Debug.LogError("[HapticsManager] Cannot send command, not initialized.");
//            return;
//        }

//        if (ble == null)
//        {
//            Debug.LogError("[HapticsManager] BLE transport is null.");
//            return;
//        }

//        ble.WriteString(command);
//        SetStatus("Sent: " + command);
//    }

//    public void AllOff()
//    {
//        SendCells(0, 0, 0, 0);
//    }

//    public void AllOn()
//    {
//        SendCells(255, 255, 255, 255);
//    }

//    public void OnBleEvent(string message)
//    {
//        Debug.Log("[BLE EVENT] " + message);
//        SetStatus(message);
//    }

//    private void SetStatus(string message)
//    {
//        if (statusText != null)
//            statusText.text = message;
//    }
//}