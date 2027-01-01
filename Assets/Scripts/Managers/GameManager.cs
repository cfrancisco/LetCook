using System.Collections;
using System.Threading.Tasks;
using DaltonLima.Core;
using Undercooked.Appliances;
using Undercooked.Data;
using Undercooked.Model;
using Undercooked.Player;
using Undercooked.Protocol;
using Undercooked.UI;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.InputSystem;
using TMPro;

namespace Undercooked.Managers
{
    [RequireComponent(typeof(OrderManager))]
    public class GameManager : Singleton<GameManager>
    {
        [SerializeField] private DishTray dishTray;
        [SerializeField] private OrderManager orderManager;
        [SerializeField] private TutorialManager tutorialManager;
        [SerializeField] private LevelData level1;
        [SerializeField] private CameraManager cameraManager;
        [SerializeField] private InputController inputController;
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private GameObject notificationBox;
        [SerializeField] private TextMeshProUGUI textPhaseName;
        [SerializeField] private TMP_FontAsset deliveriesPanelFont;

        // [SerializeField] private DatabaseToCsv databaseToCsv;

        public const float TimeToReturnPlateSeconds = 3f;

        private Coroutine _countdownCoroutine;
        private readonly WaitForSeconds _timeToReturnPlate = new WaitForSeconds(TimeToReturnPlateSeconds);
        private readonly WaitForSeconds _oneSecondWait = new WaitForSeconds(1f);
        private static int _score;
        private PhaseConfig _phase;
        private bool _isPhaseOver;

        // The clock of the phase, on screen and in the CSV timestamps: seconds left in a phase
        // that ends by time, seconds elapsed in a phase that ends by score.
        public int TimeRemaining;

        public static int Score
        {
            get => _score;
            private set
            {
                var previous = _score;
                _score = value;
                OnScoreUpdate?.Invoke(_score, _score - previous);
            }
        }

        /// <summary>The next participant's first record comes before any level sets the score to 0.</summary>
        public static void ResetScore()
        {
            Score = 0;
        }

        public static LevelData LevelData => Instance.level1;

        public delegate void CountdownTick(int TimeRemaining);
        public static event CountdownTick OnCountdownTick;
        public delegate void ScoreUpdate(int score, int delta);
        public static event ScoreUpdate OnScoreUpdate;
        public delegate void DisplayNotification(string textToDisplay, Color color, float timeToDisplay);
        public static event DisplayNotification OnDisplayNotification;
        public delegate void TimeIsOver();
        public static event TimeIsOver OnTimeIsOver;
        public delegate void LevelStart();
        public static event LevelStart OnLevelStart;

        private void Awake()
        {
#if UNITY_EDITOR
            Assert.IsNotNull(dishTray);
            Assert.IsNotNull(orderManager);
            Assert.IsNotNull(tutorialManager);
            Assert.IsNotNull(level1);
            Assert.IsNotNull(cameraManager);
            Assert.IsNotNull(inputController);
            Assert.IsNotNull(textPhaseName);
            Assert.IsNotNull(deliveriesPanelFont);
#endif
        }

        private async void Start()
        {
            Time.timeScale = 1;
            await GameLoop();
        }

        private void OnDestroy()
        {
            //  _userPressedStart = true;
        }

        private async Task GameLoop()
        {
            cameraManager.SwitchDollyCamera();

            // MenuPanelUI.InitialMenuSetActive(true);
            Debug.Log($"[CamDebug] GameLoop antes do Task.Delay(3000) t={Time.realtimeSinceStartup:F1}s");
            await Awaitable.WaitForSecondsAsync(3f);
            if (this == null) return; // the player left the scene while this waited
            Debug.Log($"[CamDebug] GameLoop depois do Task.Delay(3000) t={Time.realtimeSinceStartup:F1}s");
            //await StartMainMenuAsync();  // maybe move this out to Start()
            LevelData currentLevel = LevelManager.GetInstance().getCurrentLevel();
            Debug.Log("----------------------------");
            DebugUndercooked.DumpToConsole("[GameManager] currentLevel", currentLevel);

            await StartLevelAsync(currentLevel);
        }


        private async Task StartLevelAsync(LevelData levelData)
        {

            //_startAtMenuAction = playerInput.currentActionMap["Start@Menu"];
            // _startAtMenuAction.performed += HandleStart;
            textPhaseName.text = levelData.levelName;

            cameraManager.FocusFirstPlayer();
            Debug.Log($"[CamDebug] StartLevelAsync depois de FocusFirstPlayer t={Time.realtimeSinceStartup:F1}s");

            _phase = ProtocolSession.Config.PhaseAt(LevelManager.currentLevelIndex);
            if (ProtocolSession.Config.LastDeliveriesPanel is int last)
            {
                DeliveriesPanelUI.Show(textPhaseName, deliveriesPanelFont, last, _phase.HasLettuce);
            }
            _isPhaseOver = false;
            Score = 0;
            TimeRemaining = _phase.End.Seconds ?? 0;
            notificationBox.SetActive(true);

            await DisplayInitialNotifications();
            if (this == null) return;
            notificationBox.SetActive(false);

            orderManager.Init(levelData, _phase);
            tutorialManager.Init();

            OnLevelStart?.Invoke();

            // Unlock player movement
            // inputController.EnableGameplayControls();
            // inputController.EnableFirstPlayerController();

            inputController.OnStartPressedAtPlayer += HandlePausePressed;

            _countdownCoroutine = StartCoroutine(_phase.End.IsByScore ? ElapsedTimer() : CountdownTimer(TimeRemaining));

            //TODO: handle pause (pause timer coroutine and restart)
        }

        private void HandlePausePressed()
        {
            MenuPanelUI.PauseUnpause();
        }

        private InputAction _startAtPlayerAction;
        private bool _hasSubscribedPlayerActions;
        private bool _hasSubscribedMenuActions;

        private async Task DisplayInitialNotifications()
        {
            await NotificationUI.DisplayCenterNotificationAsync("Pronto?", new Color(.66f, .367f, .15f), 2f);
            if (this == null) return; // the player left during "Pronto?"
            await NotificationUI.DisplayCenterNotificationAsync("Vai!", new Color(.333f, .733f, .196f), 2f);
        }

        private void OnEnable()
        {
            DeliverCountertop.OnPlateDropped += HandlePlateDropped;
            OrderManager.OnOrderExpired += HandleOrderExpired;
            OrderManager.OnOrderDelivered += HandleOrderDelivered;
        }

        private void OnDisable()
        {
            DeliverCountertop.OnPlateDropped -= HandlePlateDropped;
            OrderManager.OnOrderExpired -= HandleOrderExpired;
            OrderManager.OnOrderDelivered -= HandleOrderDelivered;
        }

        private static void HandleResumeButton()
        {
            MenuPanelUI.PauseUnpause();
        }


        private void HandleOrderDelivered(Order order, int tipCalculated)
        {
            Score += _phase.PointsFor(order.Dish) + tipCalculated;
            if (!_isPhaseOver && _phase.End.IsReachedBy(Score))
            {
                StopCoroutine(_countdownCoroutine);
                EndPhase("Meta atingida!");
            }
        }

        private void HandleOrderExpired(Order order)
        {
            Score -= _phase.Expiration.Penalty;
        }

        public void Pause()
        {
            // player controller ignore input
            MenuPanelUI.PauseUnpause();
            //StopCoroutine(_countdownCoroutine);
        }

        public void Unpause()
        {
            // restore player input (event?)
            //Time.timeScale = 1;
            MenuPanelUI.PauseUnpause();
            //_countdownCoroutine = StartCoroutine(CountdownTimer(TimeRemaining));
        }

        private void HandlePlateDropped(Plate plate)
        {
            orderManager.CheckIngredientsMatchOrder(plate.Ingredients, plate.IsWithAssistant);
            plate.RemoveAllIngredients();
            StartCoroutine(ReturnPlateDirty(plate));
        }

        private IEnumerator ReturnPlateDirty(Plate plate)
        {
            plate.gameObject.SetActive(true);
            // For Now, we disable the Dirty/Clean mechanic.
            // plate.SetDirty();
            yield return _timeToReturnPlate;
            dishTray.AddDirtyPlate(plate);
        }

        private IEnumerator CountdownTimer(int timeInSeconds)
        {
            TimeRemaining = timeInSeconds;
            while (TimeRemaining > 0)
            {
                TimeRemaining--;
                yield return _oneSecondWait;
                OnCountdownTick?.Invoke(TimeRemaining);
            }

            EndPhase("Tempo Encerrado!");
        }

        // A phase that ends by score has no time limit.
        private IEnumerator ElapsedTimer()
        {
            TimeRemaining = 0;
            while (true)
            {
                yield return _oneSecondWait;
                TimeRemaining++;
                OnCountdownTick?.Invoke(TimeRemaining);
            }
        }

        private async void EndPhase(string message)
        {
            _isPhaseOver = true;
            // From here on the keys do nothing: the chef stays still and can't ask for help or pause
            // while the message and the questionnaire are on the screen.
            FindObjectOfType<PlayerController>()?.DeactivatePlayer();
            notificationBox.SetActive(true);

            await NotificationUI.DisplayCenterNotificationAsync(message, new Color(.66f, .367f, .15f), 3f);
            if (this == null) return;
            notificationBox.SetActive(false);

            inputController.OnStartPressedAtMenu -= HandlePausePressed;
            //inputController.EnableMenuControls();

            // pause time?
            //Time.timeScale = 0;
            // The distractor question ("Quão difícil foi essa fase?") was removed: go straight to
            // the emojigrid. HandleGoToFeedbackMenu also moves on to the next level, as the
            // distractor's button did.
            MenuPanelUI.HandleGoToFeedbackMenu();

            // Stop OrderManager
            orderManager.StopAndClear();


            // TODO: Show summary end screen - prompt to play again


        }
    }
}