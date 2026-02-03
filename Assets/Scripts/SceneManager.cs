using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
    public string c;
    public void OnButtonPressed()
    {
        SceneManager.LoadScene(c);
    }
}