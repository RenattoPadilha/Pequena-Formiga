using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tela de início: "Jogar" abre o mapa de seleção de fases, "Sair" fecha o jogo.
/// Funciona com mouse e com teclado/controle (o primeiro botão já começa selecionado).
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string mapSceneName = "Map";
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    [Header("Audio")]
    [SerializeField] private AudioClip navigationClip;
    [SerializeField] private AudioClip confirmClip;

    private GameObject lastSelectedObject;

    private bool isLoading;

    private void Awake()
    {
        if (playButton) playButton.onClick.AddListener(Play);
        if (quitButton) quitButton.onClick.AddListener(Quit);

#if UNITY_WEBGL
        // No navegador não existe "fechar o jogo".
        if (quitButton) quitButton.gameObject.SetActive(false);
#endif
    }

    private void Start()
    {
        if (playButton && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        
        lastSelectedObject = EventSystem.current.currentSelectedGameObject;
    }

    private void Update()
    {
        // Se o mouse "roubar" a seleção (clique no vazio), devolve para o teclado continuar funcionando.
        if (EventSystem.current && EventSystem.current.currentSelectedGameObject == null && playButton)
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        
        GameObject currentSelected =
            EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject
                : null;

        if (currentSelected != null &&
            currentSelected != lastSelectedObject)
        {
            if (AudioManager.Instance != null && navigationClip != null)
            {
                AudioManager.Instance.PlaySFX(navigationClip);
            }
        }

        lastSelectedObject = currentSelected;
    }

    public void Play()
    {
        if (AudioManager.Instance != null && confirmClip != null)
        {
            AudioManager.Instance.PlaySFX(confirmClip);
        }

        if (isLoading) return;
        isLoading = true;
        SceneManager.LoadScene(mapSceneName);
    }

    public void Quit()
    {

        if (AudioManager.Instance != null && confirmClip != null)
        {
            AudioManager.Instance.PlaySFX(confirmClip);
        }

        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif
    }
}
