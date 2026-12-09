using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    [SerializeField] private TMP_Text keyText;
    public int keys = 0;
    private string firstGameplayScene;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        firstGameplayScene = "SampleScene";
    }

    private void Start() { UpdateKeyText(); }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Going back to the menu or restarting the first gameplay scene starts a fresh run.
        if (scene.name == "MainMenu" || scene.name == firstGameplayScene)
            ResetInventory();

        keyText = GameObject.Find("Keys")?.GetComponent<TMP_Text>();
        UpdateKeyText();
    }

    public void AddKey()
    {
        keys++;
        UpdateKeyText();
    }

    public bool UseKey()
    {
        if (keys <= 0) return false;
        keys--;
        UpdateKeyText();
        return true;
    }

    public void ResetInventory()
    {
        keys = 0;
        UpdateKeyText();
    }

    public void UpdateKeyText()
    {
        if (keyText != null) keyText.text = keys.ToString();
    }
}
