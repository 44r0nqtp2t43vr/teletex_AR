using UnityEngine;

public class HapticChannelTester : MonoBehaviour
{
    public void TestL0()
    {
        HapticsManager.Instance.SendCells(255, 0, 0, 0);
    }

    public void TestL1()
    {
        HapticsManager.Instance.SendCells(0, 255, 0, 0);
    }

    public void TestR0()
    {
        HapticsManager.Instance.SendCells(0, 0, 255, 0);
    }

    public void TestR1()
    {
        HapticsManager.Instance.SendCells(0, 0, 0, 255);
    }

    public void AllOff()
    {
        HapticsManager.Instance.SendCells(0, 0, 0, 0);
    }
}