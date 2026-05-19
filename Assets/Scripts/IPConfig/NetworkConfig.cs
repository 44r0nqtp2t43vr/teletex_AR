using UnityEngine;

public static class NetworkConfig
{
    private const string IP_KEY = "BaseIPAddress";
    private const string DEFAULT_IP = "192.168.0.158";

    public static string BaseIP
    {
        get => PlayerPrefs.GetString(IP_KEY, DEFAULT_IP);
        set
        {
            PlayerPrefs.SetString(IP_KEY, value);
            PlayerPrefs.Save();
        }
    }
}