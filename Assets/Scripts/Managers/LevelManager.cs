using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using DaltonLima.Core;
using Undercooked.Data;
using Undercooked.Protocol;
using UnityEditor;

namespace Undercooked.Managers
{

    // NB: ScriptableObject Singleton needed for Serialization
    // even during play mode recompiles
    public class LevelManager : ScriptableObject
    {

        [SerializeField] public LevelData[] levels;

        public static string AssistantSceneName = "SelectAssistant";
        public static string TutorialSceneName = "TutorialPhase";
        public static string MenuSceneName = "Menu";
        public static string TrainingSceneName = "LevelTraining";
        public static string GameSceneName = "LevelTraining";


        /// <summary>Index of the last phase of the session, set by the configuration.</summary>
        public static int LastLevelIndex => ProtocolSession.Config.Phases.Count;

        /// <summary>
        /// True while a phase started by "Iniciar fase aleatória" is being played. It is one phase
        /// only, and its files are marked as a test.
        /// </summary>
        public static bool IsTestPhase { get; private set; }

        public static int currentLevelIndex = 0;
        public static LevelData currentLevel;
        public static LevelManager _instance;

        private void StartLevels()
        {
            LevelManager.currentLevelIndex = 0;

            // Copies, so that a session never changes the assets.
            var phases = ProtocolSession.Config.Phases;
            this.levels = new LevelData[phases.Count + 2];
            this.levels[0] = LoadLevel("Levels/LevelTreino", 0, "Treino", ProtocolSession.Config.Training);
            for (int i = 1; i <= phases.Count; i++)
            {
                this.levels[i] = LoadLevel("Levels/Level" + i, i, "Fase " + i, phases[i - 1]);
            }
            // After the last phase the index is one past it.
            this.levels[phases.Count + 1] = this.levels[0];
        }

        // The project has Level1 to Level10; a longer protocol repeats Level1.
        private static LevelData LoadLevel(string path, int index, string name, PhaseConfig phase)
        {
            var asset = Resources.Load<LevelData>(path);
            if (asset == null) asset = Resources.Load<LevelData>("Levels/Level1");
            var level = Instantiate(asset);
            level.levelIndex = index;
            level.levelName = name;
            level.durationTime = phase.End.Seconds ?? 0;
            level.lastScore = 0;
            return level;
        }

        public static LevelManager GetInstance()
        {
            if (!_instance)
            {
                // NB: FindObjectOfType is used to retrieve the instance
                // when play mode recompiles
                _instance = FindObjectOfType<LevelManager>();
            }
            if (!_instance)
            {

                // NB: create the Singleton, and initialise its values
                _instance = CreateInstance<LevelManager>();
                _instance.StartLevels();
            }
            return _instance;
        }

        public void UpToNextLevel()
        {
            // Setting the Score in last levelData; 
            Debug.Log("[LevelManager] UpToNextLevel.");
            this.levels[LevelManager.currentLevelIndex].setLastScore(GameManager.Score);

            LevelManager.currentLevelIndex++;
            LevelManager.currentLevel = levels[LevelManager.currentLevelIndex];
        }


        /// <summary>
        /// Before each phase, the participant chooses the helper. In a phase without one, a message
        /// takes the place of that screen: nobody is chosen and no game is used.
        /// </summary>
        public void LoadAssistantScene()
        {
            if (!ProtocolSession.Config.HasAssistantAt(LevelManager.currentLevelIndex))
            {
                DatabaseToCsv.GetInstance().setNoAssistant();
                bool chefDelivery = ProtocolSession.Config.PhaseAt(LevelManager.currentLevelIndex)?.ChefDelivery == true;
                UI.DialogUI.Open(this.getCurrentLevel().levelName + ": sem ajudante",
                    "Nesta fase não há ajudante, você faz tudo.\n\nPasse pela abertura à esquerda para cortar os alimentos " +
                    (chefDelivery
                        ? "na tábua. Os pratos prontos podem ser entregues do seu lado.\n\n"
                        : "na tábua e para levar os pratos prontos ao balcão de entrega.\n\n") +
                    "A tecla ESPAÇO também serve para cortar.",
                    "Começar", this.LoadGameScene);
                return;
            }
            Debug.Log("[Level Manager] Loading Assistant Selection Scene. ");
            SceneManager.LoadScene(LevelManager.AssistantSceneName, LoadSceneMode.Single);
        }


        public void LoadMenuScene()
        {
            Debug.Log("[Level Manager] Loading Main Menu Scene. ");
            SceneManager.LoadScene(LevelManager.MenuSceneName, LoadSceneMode.Single);
        }
        public void LoadTutorialScene()
        {
            Debug.Log("[Level Manager] Loading Written Tutorial. ");
            LevelManager.currentLevelIndex = 0;

            SceneManager.LoadScene(LevelManager.TutorialSceneName, LoadSceneMode.Single);
        }

        public void LoadGameScene()
        {
            Debug.Log("[Level Manager] currentLevelIndex: " + LevelManager.currentLevelIndex);

            Debug.Log(">> Starting level " + LevelManager.currentLevelIndex);
            DatabaseToCsv.GetInstance().CleanLevel();

            DatabaseToCsv.GetInstance().setCurrentLevel(LevelManager.currentLevelIndex);


            if (LevelManager.currentLevelIndex == 0)
            {
                // Load Training
                SceneManager.LoadScene(LevelManager.TrainingSceneName, LoadSceneMode.Single);
            }
            else
            {
                // load game scene
                SceneManager.LoadScene(LevelManager.GameSceneName, LoadSceneMode.Single);
            }

        }


        public void ReloadGameScene()
        {
            Debug.Log("[Level Manager] Reload Game Scene.");

            this.LoadGameScene();
        }



        public void setCurrentLevel(LevelData cl)
        {
            Debug.Log(">> Starting level " + cl.levelName);
            LevelManager.currentLevel = cl;
        }


        public LevelData getCurrentLevel()
        {
            return this.levels[LevelManager.currentLevelIndex];
        }


        public LevelData getLevelN(int levelIndex)
        {
            return this.levels[levelIndex];
        }

        public void goToLevelN(int _currentLevelIndex)
        {
            LevelManager.currentLevelIndex = _currentLevelIndex;
            LevelManager.currentLevel = this.levels[_currentLevelIndex];
        }

        public void goToNextLevel()
        {
            if (currentLevelIndex == LastLevelIndex)
            {
                this.goToEndGame();
            }

            LevelManager.currentLevelIndex++;
            LevelManager.currentLevel = this.levels[LevelManager.currentLevelIndex];
        }

        /// <summary>
        /// True once the last level is over. UpToNextLevel runs when a level's time ends, so
        /// after the last phase the index is already past LastLevelIndex.
        /// </summary>
        public static bool IsSessionOver(int levelIndex)
        {
            return IsTestPhase || levelIndex > LastLevelIndex;
        }

        /// <summary>
        /// Button "Iniciar fase aleatória": plays one phase of the session's configuration, chosen
        /// at random with a random helper (if it has one), without the questionnaire, the written tutorial and the
        /// training that come before the phases.
        /// </summary>
        public void StartTestPhase()
        {
            PrepareNextSession();
            LevelManager.IsTestPhase = true;
            this.goToLevelN(Random.Range(1, LastLevelIndex + 1));

            if (ProtocolSession.Config.HasAssistantAt(LevelManager.currentLevelIndex))
            {
                var helpers = AddedAssistants.AllModels().Where(h => h.getGameAvailable() > 0).ToArray();
                var helper = helpers[Random.Range(0, helpers.Length)];
                PlayerPrefs.SetInt("selectedCharacter", helper.AssistentIndex); // read by LoadCharacter
                DatabaseToCsv.GetInstance().setAssistant(helper);
            }
            else
            {
                DatabaseToCsv.GetInstance().setNoAssistant();
            }

            this.LoadGameScene();
        }

        /// <summary>
        /// End of the session: downloads the results, shows the credits and, when the
        /// participant closes them, goes back to the menu ready for a new session. A test phase
        /// has a message in the place of the credits.
        /// </summary>
        public void goToEndGame()
        {
            Debug.Log("[Level Manager] End of the session.");
            DatabaseToCsv.GetInstance().DownloadResults();
            // Over the screen opened below, until the participant closes it.
            DatabaseToCsv.GetInstance().ShowEndPanel(finished: true);
            if (IsTestPhase)
            {
                UI.DialogUI.Open("Fim da fase de teste",
                    "Os arquivos desta fase foram baixados com \"" + DatabaseToCsv.TestPrefix.TrimEnd('_') +
                    "\" no nome, para não se misturarem com os dados da pesquisa.",
                    "Voltar ao início", this.GoBackToMenu);
                return;
            }
            Credits.CreditsUI.Open(this.GoBackToMenu);
        }

        /// <summary>
        /// The participant left before the end: downloads what was recorded so far, marked as
        /// incomplete.
        /// </summary>
        public void DownloadIncompleteSession()
        {
            if (DatabaseToCsv.HasRecords) DatabaseToCsv.GetInstance().DownloadResults(complete: false);
        }

        /// <summary>Forgets this session and opens the menu, ready for the next participant.</summary>
        public void GoBackToMenu()
        {
            Time.timeScale = 1f;
            LevelManager.PrepareNextSession();
            this.LoadMenuScene();
        }

        /// <summary>
        /// Clears what the game keeps between scenes, so the next participant can play in the
        /// same browser tab without reloading the page.
        /// </summary>
        private static void PrepareNextSession()
        {
            LevelManager.currentLevelIndex = 0;
            LevelManager.IsTestPhase = false;
            DatabaseToCsv.EndSession();
            MainDatabase.LifeManager.EndSession();
            GameManager.ResetScore();
            RecentDeliveries.Clear();
            TutorialManager.isOrderShown = false;
        }
    }
}