using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        NormalMode,
        CardHolding,
        SelectingHand,
        SelectingBin,
        Waiting,
    }

    [Header("Level Loop")]
    [field: SerializeField] public int currentLevel { get; private set; }

    //[field: SerializeField] 
    public GameState currentGameState { get; private set; }
    public UnityEvent<GameState> OnGameStateChange { get; private set; } = new();
    //[field: SerializeField] 
    public SelectionCondition currentSelectionCondition { get; private set; }
    public static GameManager Instance { get; private set; }
    #region SubManager Refference
    [Header("Sub Manager")]
    [SerializeField] private CookingManager cookingManager;
    public CookingManager CookingManager => cookingManager;
    [SerializeField] private DeckManager deckManager;
    public DeckManager DeckManager => deckManager;
    [SerializeField] private HandsManager handsManager;
    public HandsManager HandsManager => handsManager;
    [SerializeField] private HandsVisualManager handsVisualManager;
    public HandsVisualManager HandsVisualManager => handsVisualManager;
    [SerializeField] private PointerManager pointerManager;
    public PointerManager PointerManager => pointerManager;
    [SerializeField] private QuestManager questManager;
    public QuestManager QuestManager => questManager;
    [SerializeField] private SceneManager sceneManager;
    public SceneManager SceneManager => sceneManager;
    [SerializeField] private ScoreManager scoreManager;
    public ScoreManager ScoreManager => scoreManager;
    [SerializeField] private TurnManager turnManager;
    public TurnManager TurnManager => turnManager;
    [SerializeField] private CardEffectManager cardEffectManager;
    public CardEffectManager CardEffectManager => cardEffectManager;
    [SerializeField] private InputManager inputManager;
    public InputManager InputManager => inputManager;
    [SerializeField] private ResourceManager resourceManager;
    public ResourceManager ResourceManager => resourceManager;
    [SerializeField] private ServeTableManager serveTableManager;
    public ServeTableManager ServeTableManager => serveTableManager;
    [SerializeField] private TrashBinManager trashBinManager;
    public TrashBinManager TrashBinManager => trashBinManager;
    [SerializeField] private UiManager uiManager;
    public UiManager UiManager => uiManager;
    [SerializeField] private ObjectPooling objectPooling;
    public ObjectPooling ObjectPooling => objectPooling;
    #endregion

    void Awake()
    {
        Singleton();
        InitManagers();
        SetUpFirstLevel();
    }
    void InitManagers()
    {
        objectPooling.Init(this);
        questManager.Init(this);
        uiManager.Init(this);
        pointerManager.Init(this);
        deckManager.Init(this);
        trashBinManager.Init(this);
        handsVisualManager.Init(this);
        handsManager.Init(this);
        resourceManager.Init(this);
        turnManager.Init(this);
        sceneManager.Init(this);
        cardEffectManager.Init(this);
        scoreManager.Init(this);
    }
    
    private void Singleton()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }


    public bool SwitchGameState(GameState targetGameState)
    {
        if (currentGameState == targetGameState)
        {
            return false;
        }

        currentGameState = targetGameState;
        OnGameStateChange.Invoke(currentGameState);

        return true;
    }
    public void SwitchToSelectionState(SelectionCondition selectionCon, GameState targetSelectingState)
    {
        if (targetSelectingState == GameState.NormalMode) return;

        currentSelectionCondition = selectionCon;
        SwitchGameState(targetSelectingState);
    }


    #region GameLoop

    public void GameOver()
    {
        SetUpFirstLevel();
        ClearScene();
        resourceManager.Reset();
        deckManager.Reset();
    }

    public void NextLevel()
    {
        currentLevel += 1;
        ClearScene();
        ScoreManager.SetUpTargetScore((int)QuestManager.CalculateLevelTargetScore
        (QuestManager.baseTargetScore, currentLevel, QuestManager.scoreIncreaseRate));
        UiManager.UpdateLevelText(currentLevel);

        UiManager.EnablePopUp("Start");
    }

    public void SetUpFirstLevel()
    {
        currentLevel = 1;
        ScoreManager.SetUpTargetScore(QuestManager.baseTargetScore);
        UiManager.UpdateLevelText(currentLevel);
        
        UiManager.EnablePopUp("Start");
    }

    private void ClearScene()
    {
        handsManager.DiscardHand();
        DeckManager.RecycleDeck();

        ServeTableManager.Reset();
        TurnManager.Reset();
        SceneManager.Reset();
        ScoreManager.Reset();  
        UiManager.Reset();
    }

    #endregion
}
