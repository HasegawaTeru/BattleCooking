using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleManager : MonoBehaviour
{
    // スタートボタンが押されたとき
    public void OnStartButton()
    {
        SceneManager.LoadScene("TownScene");
    }
}