using UnityEngine;

public class TextileMenuOpener : MonoBehaviour
{
    [SerializeField] private GameObject textileMenu;
    [SerializeField] private TextileInventoryLoader textileLoader;

    public void ToggleTextileMenu()
    {
        bool willOpen = !textileMenu.activeSelf;
        textileMenu.SetActive(willOpen);

        if (willOpen)
        {
            Debug.Log("Textile menu opened");
            textileLoader.LoadIfNeeded();
        }
        else
        {
            Debug.Log("Textile menu closed");
        }
    }

    public void OpenTextileMenu()
    {
        textileMenu.SetActive(true);
        textileLoader.LoadIfNeeded();
    }

    public void CloseTextileMenu()
    {
        textileMenu.SetActive(false);
    }
}