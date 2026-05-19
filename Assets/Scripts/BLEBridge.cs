using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Android;

public class BLEBridge : MonoBehaviour
{
    AndroidJavaObject bleManager;

    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        RequestPermissions();
        SetupJavaBridge();
#endif
    }

    // LINK THIS TO DUOBUNNYBTN
    public void StartScan()
    {
        Debug.Log("DuoBunny Button Clicked!");

#if UNITY_ANDROID && !UNITY_EDITOR
        if (bleManager != null)
        {
            bleManager.Call("startScan");
        }
        else
        {
            Debug.LogError("BLE Manager not initialized yet!");
        }
#endif
    }

    private void SetupJavaBridge()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            
            // This matches your new package: com.teletex.ble
            bleManager = new AndroidJavaObject("com.teletex.ble.BleManager", activity);
        }
#endif
    }

    void RequestPermissions()
    {
        // Bluetooth and Location are required for scanning on Android
        string[] permissions = {
            "android.permission.BLUETOOTH_SCAN",
            "android.permission.BLUETOOTH_CONNECT",
            "android.permission.ACCESS_FINE_LOCATION"
        };

        foreach (string permission in permissions)
        {
            if (!Permission.HasUserAuthorizedPermission(permission))
            {
                Permission.RequestUserPermission(permission);
            }
        }
    }
}
//using UnityEngine;
//using UnityEngine.Android;

//public class BLEBridge : MonoBehaviour
//{
//    public void StartScan()
//    {
//        Debug.Log("Button Clicked!");

//#if UNITY_ANDROID && !UNITY_EDITOR
//        // The actual Java call only happens on the phone
//        // bleManager.Call("startScan"); 
//#endif
//    }
//    //public void StartScan()
//    //{
//    //    Debug.Log("Success! The button found the function.");
//    //}

//    //public void ConnectionTest()
//    //{
//    //    Debug.Log("Connection Test Triggered");
//    //}

//}

////using UnityEngine;
////using UnityEngine.Android;

////public class BLEBridge : MonoBehaviour
////{
////    AndroidJavaObject bleManager;

////    void Start()
////    {
////#if UNITY_ANDROID && !UNITY_EDITOR
////        RequestPermissions();
////        SetupJavaBridge();
////#endif
////    }

////    // TEST
////    public void StartScan()
////    {
////        Debug.Log("StartScan triggered from Button!");

////#if UNITY_ANDROID && !UNITY_EDITOR
////        if (bleManager != null) 
////        {
////            bleManager.Call("startScan");
////        }
////        else 
////        {
////            Debug.LogError("Java BleManager not initialized!");
////        }
////#endif
////    }

////    private void SetupJavaBridge()
////    {
////#if UNITY_ANDROID && !UNITY_EDITOR
////        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
////        {
////            AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
////            // This matches your Java package
////            bleManager = new AndroidJavaObject("com.yourapp.ble.BleManager", activity);
////        }
////#endif
////    }

////    void RequestPermissions()
////    {
////        // existing permission logic
////        if (!Permission.HasUserAuthorizedPermission("android.permission.BLUETOOTH_CONNECT"))
////            Permission.RequestUserPermission("android.permission.BLUETOOTH_CONNECT");

////        if (!Permission.HasUserAuthorizedPermission("android.permission.BLUETOOTH_SCAN"))
////            Permission.RequestUserPermission("android.permission.BLUETOOTH_SCAN");

////        if (!Permission.HasUserAuthorizedPermission("android.permission.ACCESS_FINE_LOCATION"))
////            Permission.RequestUserPermission("android.permission.ACCESS_FINE_LOCATION");
////    }
////}
//////using UnityEngine;
//////using UnityEngine.Android;

//////public class BLEBridge : MonoBehaviour
//////{
//////    AndroidJavaObject bleManager;

//////    //void Start()
//////    //{
//////    //    #if UNITY_ANDROID && !UNITY_EDITOR
//////    //    RequestPermissions();

//////    //    AndroidJavaClass unityPlayer =
//////    //        new AndroidJavaClass("com.unity3d.player.UnityPlayer");

//////    //    AndroidJavaObject activity =
//////    //        unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

//////    //    bleManager = new AndroidJavaObject(
//////    //        "com.yourapp.ble.BleManager",
//////    //        activity
//////    //    );
//////    //    #endif
//////    //}
//////    void Start()
//////    {
//////        #if UNITY_ANDROID && !UNITY_EDITOR
//////        RequestPermissions();
//////        SetupJavaBridge();
//////        #endif
//////    }

//////    public void StartScan()
//////    {
//////        Debug.Log("DuoBunny Button Pressed!");
//////        #if UNITY_ANDROID && !UNITY_EDITOR
//////        if(bleManager != null) bleManager.Call("startScan");
//////        #endif
//////    }

//////    private void SetupJavaBridge()
//////    {
//////    #if UNITY_ANDROID && !UNITY_EDITOR
//////        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
//////        {
//////            AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
//////            bleManager = new AndroidJavaObject("com.yourapp.ble.BleManager", activity);
//////        }
//////    #endif
//////    }

//////    void RequestPermissions()
//////    {
//////        if (!Permission.HasUserAuthorizedPermission("android.permission.BLUETOOTH_CONNECT"))
//////        {
//////            Permission.RequestUserPermission("android.permission.BLUETOOTH_CONNECT");
//////        }

//////        if (!Permission.HasUserAuthorizedPermission("android.permission.BLUETOOTH_SCAN"))
//////        {
//////            Permission.RequestUserPermission("android.permission.BLUETOOTH_SCAN");
//////        }

//////        if (!Permission.HasUserAuthorizedPermission("android.permission.ACCESS_FINE_LOCATION"))
//////        {
//////            Permission.RequestUserPermission("android.permission.ACCESS_FINE_LOCATION");
//////        }
//////    }

//////    //public void StartScan()
//////    //{
//////    //#if UNITY_ANDROID && !UNITY_EDITOR
//////    //        bleManager.Call("startScan");
//////    //#endif
//////    //}
//////}
////////using UnityEngine;

////////public class BLEBridge : MonoBehaviour
////////{
////////    AndroidJavaObject bleManager;

////////    void Start()
////////    {
////////#if UNITY_ANDROID && !UNITY_EDITOR
////////        AndroidJavaClass unityPlayer =
////////            new AndroidJavaClass("com.unity3d.player.UnityPlayer");

////////        AndroidJavaObject activity =
////////            unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

////////        bleManager = new AndroidJavaObject(
////////            "com.yourapp.ble.BleManager",
////////            activity
////////        );
////////#endif
////////    }

////////    public void StartScan()
////////    {
////////#if UNITY_ANDROID && !UNITY_EDITOR
////////        bleManager.Call("startScan");
////////#endif
////////    }

////////    public void SendHaptic(byte[] data)
////////    {
////////#if UNITY_ANDROID && !UNITY_EDITOR
////////        bleManager.Call(
////////            "sendData",
////////            "YOUR_SERVICE_UUID",
////////            "YOUR_CHAR_UUID",
////////            data
////////        );
////////#endif
////////    }
////////}
