using DaltonLima.Core;
using Lean.Transition;
using TMPro;
using Undercooked.Data;
using Undercooked.Managers;
using Undercooked.Protocol;
using Undercooked.Questionnaire;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Assertions;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Undercooked.UI
{
    public class MenuPanelUI : Singleton<MenuPanelUI>
    {
        // [Header("Notification UI")]
        // [SerializeField] private GameObject notificationUi;


        [Header("Title Animation")]
        [SerializeField] private GameObject titleMenu;

        [Header("InitialMenu")]
        [SerializeField] private GameObject initialMenu;
        /*
        [SerializeField] private Button mainQuitButton;
        [SerializeField] private Button startTrainButton;
        [SerializeField] private Button startGameButton;
        */
        private CanvasGroup _initalMenuCanvasGroup;
        [Space]

        [Header("PauseMenu")]
        [SerializeField] private GameObject pauseMenu;
        [SerializeField] private GameObject feedbackMenu;
        
        [SerializeField] private GameObject feedbackDificultMenu;
        [SerializeField] private GameObject gameOverMenu;
        [SerializeField] private GameObject samLayer;
        [SerializeField] private GameObject emojiLayer;

        private CanvasGroup _pauseMenuCanvasGroup;


        [Header("Buttons")]
        [SerializeField] private GameObject firstSelectedPauseMenu;
        [SerializeField] private Button quitButton_Pause;
        [Space]



        [Header("GameOverMenu")]
        private CanvasGroup _gameOverMenuCanvasGroup;
        [SerializeField] private GameObject firstSelectedGameOverMenu;
        [SerializeField] private AudioClip successClip;

        [Header("Buttons")]
        [SerializeField] private Button restartButton_GameOver;
        [SerializeField] private Button quitButton_GameOver;

        [Header("GameOver Stars")]
        [SerializeField] private Image star1;
        [SerializeField] private Image star2;
        [SerializeField] private Image star3;
        [SerializeField] private TextMeshProUGUI scoreStar1Text;
        [SerializeField] private TextMeshProUGUI scoreStar2Text;
        [SerializeField] private TextMeshProUGUI scoreStar3Text;
        [SerializeField] private TextMeshProUGUI scoreText;

        public delegate void ButtonPressed();
        public static ButtonPressed OnResumeButton;
        public static ButtonPressed OnRestartButton;
        public static ButtonPressed OnQuitButton;

        private void Awake()
        {
            _initalMenuCanvasGroup = initialMenu.GetComponent<CanvasGroup>();
            _pauseMenuCanvasGroup = pauseMenu.GetComponent<CanvasGroup>();
            _gameOverMenuCanvasGroup = gameOverMenu.GetComponent<CanvasGroup>();

#if UNITY_EDITOR
            Assert.IsNotNull(initialMenu);
            Assert.IsNotNull(pauseMenu);
            Assert.IsNotNull(gameOverMenu);
            Assert.IsNotNull(feedbackMenu);
            Assert.IsNotNull(_initalMenuCanvasGroup);
            Assert.IsNotNull(_gameOverMenuCanvasGroup);
            Assert.IsNotNull(_pauseMenuCanvasGroup);
            Assert.IsNotNull(star1);
            Assert.IsNotNull(star2);
            Assert.IsNotNull(star3);
            Assert.IsNotNull(scoreStar1Text);
            Assert.IsNotNull(scoreStar2Text);
            Assert.IsNotNull(scoreStar3Text);
            Assert.IsNotNull(scoreText);
#endif

            SetUpStartScreen();

            // initialMenu.SetActive(false);
            //   pauseMenu.SetActive(false);
            //   gameOverMenu.SetActive(false);
            //_initalMenuCanvasGroup.alpha = 0f;
            // _pauseMenuCanvasGroup.alpha = 0f;
            // _gameOverMenuCanvasGroup.alpha = 0f;
        }

        /// <summary>
        /// Shows the name of the configuration that came in the link, and hides the button of the
        /// test phase in the link of the participants.
        /// </summary>
        public void SetUpStartScreen()
        {
            _ = ProtocolSession.Result; // the link is read together with the configuration

            var testButton = (RectTransform)initialMenu.transform.Find("StartGameButton");
            testButton.gameObject.SetActive(ProtocolSession.AllowsTestPhase);
            if (!ProtocolSession.AllowsTestPhase)
            {
                // The last button takes the empty place.
                var quitButton = (RectTransform)initialMenu.transform.Find("QuitButton");
                quitButton.anchoredPosition = testButton.anchoredPosition;
            }

            if (ProtocolSession.LinkName != null)
            {
                var text = OverlayUI.CreateText("ConfigName", initialMenu.transform, ConfigurationLabel(), 38f, FontStyles.Bold,
                    TextAlignmentOptions.Center, new Vector2(0f, 125f), new Vector2(1400f, 60f));
                text.color = OverlayUI.HintColor;
                text.enableAutoSizing = true;
                text.fontSizeMin = 18f;
                text.fontSizeMax = 38f;
            }
        }

        private static string ConfigurationLabel()
        {
            if (ProtocolSession.IsDraft)
            {
                // Null when the draft is invalid: ProtocolStartup covers this screen with the problems.
                var config = ProtocolSession.Result.Config;
                string time = ProtocolLink.DraftTimeFromPage();
                return "Rascunho não publicado: " + config?.StudyCode + "-" + config?.ConfigVersion +
                       (string.IsNullOrEmpty(time) ? "" : ", de " + time);
            }
            return "Configuração: " + ProtocolSession.ShortName + (ProtocolSession.AllowsTestPhase ? " (link de teste)" : "");
        }

        public void AnimationUp()
        {
            Vector3 _inputDirection = new Vector3(0.5f, 0.5f, 0.5f);

            titleMenu.transform.localScale = _inputDirection;
            titleMenu.transform
                .localScaleTransition(Vector3.one, 2f, LeanEase.Bounce);
        }

        /*
        private void AddButtonListeners()
        {
            // For Main Menu.
            mainQuitButton.onClick.AddListener(HandleQuitButton);
            startTrainButton.onClick.AddListener(HandleStartTrainButton);
            startGameButton.onClick.AddListener(HandleStartGameButton);
        }

        private void RemoveButtonListeners()
        {
           // restartButton_GameOver.onClick.RemoveAllListeners();
            mainQuitButton.onClick.RemoveAllListeners();
            startTrainButton.onClick.RemoveAllListeners();
            startGameButton.onClick.RemoveAllListeners();
        }
        */

        public static void HandleResumeButton()
        {
            Debug.Log("HandleResumeButton");
            //   OnResumeButton?.Invoke();
            MenuPanelUI.Unpause();
        }

        public static void HandleRestartButton()
        {

            LevelManager.GetInstance().ReloadGameScene();
            //GameOverMenu();
            //OnRestartButton?.Invoke();
        }

        /// <summary>
        /// "Sair", in the start screen and in the pause. A game in the browser can't close itself
        /// (Application.Quit only freezes it), so this ends the session and goes back to the start.
        /// </summary>
        public static void HandleQuitButton()
        {
            if (DatabaseToCsv.IsSessionOpen)
            {
                AskToLeaveSession(() =>
                {
                    if (DatabaseToCsv.HasRecords) DatabaseToCsv.GetInstance().ShowEndPanel(finished: false);
                    LevelManager.GetInstance().GoBackToMenu();
                });
                return;
            }

            if (Application.platform == RuntimePlatform.WebGLPlayer || Application.isEditor)
            {
                DialogUI.Open("Nenhuma sessão em andamento", "Para sair do jogo, feche esta aba do navegador.",
                    "Voltar", null, null, FindSendEmojiGridButton());
                return;
            }

            Debug.Log("[MenuPanel] Closing Game.");
            Application.Quit();
        }

        /// <summary>
        /// Warns that the session is not finished. If the person agrees, downloads what was
        /// recorded so far and then runs onLeave.
        /// </summary>
        private static void AskToLeaveSession(System.Action onLeave)
        {
            bool hasRecords = DatabaseToCsv.HasRecords;
            string message = hasRecords
                ? "Os arquivos com as respostas dadas até aqui serão baixados com \"" +
                  DatabaseToCsv.IncompletePrefix.TrimEnd('_') + "\" no nome. Uma fase em andamento não será salva."
                : "Nenhuma resposta foi salva ainda, então não há nada para baixar.";

            DialogUI.Open("A sessão ainda não terminou", message + "\n\nNão será possível continuar esta sessão depois.",
                hasRecords ? "Baixar e sair" : "Sair",
                () =>
                {
                    LevelManager.GetInstance().DownloadIncompleteSession();
                    onLeave();
                },
                "Continuar na sessão", FindSendEmojiGridButton());
        }

        /// <summary>"Iniciar fase aleatória", for tests: goes straight to a phase.</summary>
        public static void HandleStartTestPhaseButton()
        {
            if (DatabaseToCsv.IsSessionOpen)
            {
                AskToLeaveSession(() => LevelManager.GetInstance().StartTestPhase());
                return;
            }
            LevelManager.GetInstance().StartTestPhase();
        }

        public static void OpenColectMoodBox()
        {
            Instance.feedbackMenu.SetActive(true);
            MenuPanelUI.HandleGoToEmojiGrid();
        }


        public static void HandleStartTrainButton()
        {
            MenuPanelUI.OpenColectMoodBox();
            DatabaseToCsv.GetInstance().ShowParticipantCode();
        }


        public static void SendBemMalToDatabase(float sliderBom, float sliderMal)
        {
            Instance.samLayer.SetActive(false); 
            Instance.feedbackMenu.SetActive(false);

        }

        public static void SendEmojigridToDatabase()
        {
            Instance.samLayer.SetActive(false); 
            Instance.feedbackMenu.SetActive(false);
            var currentLevelIndex = LevelManager.currentLevelIndex;
            Debug.Log("[MenuPanel] Going to level: " + currentLevelIndex);
            /*if (currentLevel.levelIndex == 0)
                 -1 is before tutorial
            }*/
            DatabaseToCsv.GetInstance().setEmotionFeedback();

            // Save data in CSV
            DatabaseToCsv.GetInstance().writeCSV();

            // After the last level's questionnaire, the session ends here.
            if (LevelManager.IsSessionOver(LevelManager.currentLevelIndex))
            {
                LevelManager.GetInstance().goToEndGame();
                return;
            }
            var  m_Scene = SceneManager.GetActiveScene();
            Debug.Log("[sceneName] Current scene: "+m_Scene.name);
            // Skip StarPainel if in Menu scene 
            if (m_Scene.name == "Menu")
            {
                MenuPanelUI.NextLevel();
            }
            else
            {
                MenuPanelUI.GameOverMenu();
            }
        }

        public static void NextLevel()
        {
            var currentLevelIndex = LevelManager.currentLevelIndex;

            //  if (goToLoadAssistantScene)
            if (currentLevelIndex == 0)
            {
                MenuPanelUI.StartTrainButton();
            }
            else
            {
                MenuPanelUI.HandleStartGameButton();
                return;
            }
        }

        public static void StartTrainButton()
        {
            Debug.Log("[MenuPanel] Opening Tutorial phase.");
            LevelManager.GetInstance().LoadTutorialScene();
        }




        public static void HandleStartGameButton()
        {
            Debug.Log("[MenuPanel] Start Game phase.");
            LevelManager.GetInstance().LoadAssistantScene();
        }

        public static void HandleGoToMenu()
        {
            Debug.Log("[Clicked] Go to Menu Button 2 was clicked.");
            SceneManager.LoadScene(LevelManager.MenuSceneName, LoadSceneMode.Single);
        }

        public static void HandleGoToMenuScene()
        {
            Instance.feedbackMenu.SetActive(false);
            Debug.Log("[Clicked] Go to Menu Button was clicked.");
            SceneManager.LoadScene(LevelManager.MenuSceneName, LoadSceneMode.Single);
        }

        // No longer called: the distractor question "Quão difícil foi essa fase?" was removed
        // from the protocol (Dec 2026). GameManager.TimeOver now goes straight to
        // HandleGoToFeedbackMenu. Its panel stays in the prefab, hidden.
        public static void GoFeedbackDifficultMenu()
        {
            Debug.Log("[Clicked] Go Feedback Difficult Menu.");
            Instance.feedbackDificultMenu.SetActive(true);
        }

        public static void HandleGoToFeedbackMenu()
        {
            Debug.Log("[Clicked] Open Feedback Menu.");
            Instance.feedbackDificultMenu.SetActive(false);
            Instance.feedbackMenu.SetActive(true);
            MenuPanelUI.HandleGoToEmojiGrid();
            // up one level
            LevelManager.GetInstance().UpToNextLevel();
        }

        public static void HandleGoToEmojiGrid()
        {
            Debug.Log("[Clicked] Open EmojiGrid Button was clicked.");
            Instance.feedbackMenu.SetActive(true);
            Instance.emojiLayer.SetActive(true);
            Instance.samLayer.SetActive(false);
            DatabaseToCsv.GetInstance().clearEmojiGridAnswer();
            RefreshEmojiGridSendButton();
        }

        /// <summary>
        /// The send button only works after a click on the grid, so no round is recorded without an
        /// answer. Until then a hint under the button says what is missing.
        /// </summary>
        public static void RefreshEmojiGridSendButton()
        {
            Button button = FindSendEmojiGridButton();
            if (button == null) return;

            bool answered = DatabaseToCsv.GetInstance().hasEmojiGridAnswer;
            button.colors = RoundQuestionnaireUI.WithFadedDisabledColor(button.colors);
            button.interactable = answered;

            const string hintName = "MissingAnswerHint";
            Transform hint = Instance.emojiLayer.transform.Find(hintName);
            if (hint == null)
            {
                var text = OverlayUI.CreateText(hintName, Instance.emojiLayer.transform,
                    "Clique no quadro para marcar como você está se sentindo.", 28f, FontStyles.Italic,
                    TextAlignmentOptions.Top, new Vector2(515f, -215f), new Vector2(460f, 110f));
                text.color = OverlayUI.HintColor;
                hint = text.transform;
            }
            hint.gameObject.SetActive(!answered);
        }

        // Called by the emojigrid's send button (SendEmojiGridButton in MenuPanelUI.prefab).
        // Opens the questionnaire that replaced the SAM (EAPB + round questions), then saves
        // everything and moves on exactly as the SAM's send button used to.
        public static void HandleGoToRoundQuestions()
        {
            Debug.Log("[Clicked] Open round questionnaire.");
            if (RoundQuestionnaireUI.IsOpen || !DatabaseToCsv.GetInstance().hasEmojiGridAnswer)
            {
                return;
            }

            Instance.emojiLayer.SetActive(false);
            Instance.samLayer.SetActive(false);

            // Before the tutorial (Menu scene) no round has been played yet.
            bool beforeTutorial = SceneManager.GetActiveScene().name == LevelManager.MenuSceneName;
            bool includeRoundQuestions = !beforeTutorial || RoundQuestionsConfig.AskRoundQuestionsBeforeTutorial;

            // The phase just played: the current level is already the next one.
            bool hadAssistant = ProtocolSession.Config.HasAssistantAt(DatabaseToCsv.GetInstance()._level);

            RoundQuestionnaireUI.Open(includeRoundQuestions, answers =>
            {
                DatabaseToCsv.GetInstance().setRoundAnswers(answers);
                MenuPanelUI.SendEmojigridToDatabase();
            }, FindSendEmojiGridButton(), hadAssistant);
        }

        // The questionnaire's button copies the look of the one the participant has just pressed.
        private static Button FindSendEmojiGridButton()
        {
            Transform button = Instance.emojiLayer.transform.Find("SendEmojiGridButton");
            return button != null ? button.GetComponent<Button>() : null;
        }


        public static void Unpause()
        {
            Instance.pauseMenu.SetActive(false);
            Instance._pauseMenuCanvasGroup
                    .alphaTransition(0f, .5f)
                    .JoinTransition()
                    .EventTransition(() => Instance.pauseMenu.SetActive(false))
                    .EventTransition(() => Time.timeScale = 1);
        }

        public static void OpenPause()
        {
            Debug.Log(" Pause Menu opened.");
            if (Instance.pauseMenu.activeInHierarchy == false)
            {
                Time.timeScale = 0;
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Instance.firstSelectedPauseMenu);

                Instance.pauseMenu.SetActive(true);
                Instance._pauseMenuCanvasGroup.alphaTransition(1f, .5f);
            }
        }


        public static void PauseUnpause()
        {
            if (Instance.pauseMenu.activeInHierarchy == false)
            {
                MenuPanelUI.OpenPause();
            }
            else
            {
                MenuPanelUI.Unpause();
            }
        }

        public static void GameOverMenu()
        {
            // Instance.feedbackMenu.SetActive(true);
        
            if (Instance.gameOverMenu.activeInHierarchy == false)
            {
                if (Instance.pauseMenu.activeInHierarchy)
                {
                    PauseUnpause();
                }

                Instance.gameOverMenu.SetActive(true);
                Time.timeScale = 0;
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(Instance.firstSelectedGameOverMenu);

                Instance.gameOverMenu.SetActive(true);
                Instance._gameOverMenuCanvasGroup.alphaTransition(1f, .5f);

                UpdateStars();
            }
            else
            {
                Instance.gameOverMenu.SetActive(false);
                Instance._gameOverMenuCanvasGroup
                    .alphaTransition(0f, .5f)
                    .JoinTransition()
                    .EventTransition(() => Instance.gameOverMenu.SetActive(false))
                    .EventTransition(() => Time.timeScale = 1);
            }
        }

        /*  TODO: remove this to someelse place */
        private static void UpdateStars()
        {
            int score = GameManager.Score;
            LevelData levelData = GameManager.LevelData;
            int star1Score = levelData.star1Score;
            int star2Score = levelData.star2Score;
            int star3Score = levelData.star3Score;
            Instance.scoreStar1Text.text = star1Score.ToString();
            Instance.scoreStar2Text.text = star2Score.ToString();
            Instance.scoreStar3Text.text = star3Score.ToString();
            Instance.scoreText.text = $"Score {score.ToString()}";
            Debug.Log("[Score] Final Score: " + Instance.scoreText.text);
            Instance.star1.gameObject.transform.localScale = Vector3.zero;
            Instance.star2.gameObject.transform.localScale = Vector3.zero;
            Instance.star3.gameObject.transform.localScale = Vector3.zero;

            if (score < star1Score) return;

            if (score < star2Score)
            {
                Instance.star1.gameObject.transform
                    .localScaleTransition(Vector3.one, 1f, LeanEase.Bounce);
            }
            else if (score < star3Score)
            {
                Instance.star1.gameObject.transform
                    .localScaleTransition(Vector3.one, 1f, LeanEase.Bounce)
                    .JoinTransition();
                Instance.star2.gameObject.transform
                    .localScaleTransition(Vector3.one, 1f, LeanEase.Bounce);
            }
            else
            {
                Instance.star1.gameObject.transform
                    .localScaleTransition(Vector3.one, 1f, LeanEase.Bounce)
                    .JoinTransition();
                Instance.star2.gameObject.transform
                    .localScaleTransition(Vector3.one, 1f, LeanEase.Bounce)
                    .JoinTransition();
                Instance.star3.gameObject.transform
                    .localScaleTransition(Vector3.one, 1f, LeanEase.Bounce);
            }
        }
    }
}
