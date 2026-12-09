using UnityEngine;

public class MainMenuLogoAsset : MonoBehaviour
{
    void Awake()
    {
        // Keep the menu sprites available after loading the gameplay scene.
        DontDestroyOnLoad(gameObject);
    }

    public Sprite logoLeft;
    public Sprite logoCenter;
    public Sprite logoRight;
    public Sprite menuButtonSprite;
}
