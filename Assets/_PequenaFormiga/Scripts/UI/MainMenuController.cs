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
    }

    private void Update()
    {
        // Se o mouse "roubar" a seleção (clique no vazio), devolve para o teclado continuar funcionando.
        if (EventSystem.current && EventSystem.current.currentSelectedGameObject == null && playButton)
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    public void Play()
    {
        if (isLoading) return;
        isLoading = true;
        SceneManager.LoadScene(mapSceneName);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
