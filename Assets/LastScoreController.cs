using TMPro;
using Undercooked.Data;
using Undercooked.Managers;
using UnityEngine;
using UnityEngine.Assertions;

namespace Undercooked
{
    public class LastScoreController : MonoBehaviour
    {
        [SerializeField] public string[] scores = new string[11];
        [SerializeField] public GameObject endingPanel;

        public TextMeshProUGUI lastScoreN1text;
        public TextMeshProUGUI lastScoreN2text;
        public TextMeshProUGUI allScore1Text;
        public TextMeshProUGUI allScore2Text;

        private void Awake()
        {
#if UNITY_EDITOR
            Assert.IsNotNull(this.endingPanel);
#endif
        }
        // Start is called before the first frame update
        void Start()
        {
            this.endingPanel.SetActive(false);
            this.ShowLastScores();
        }

        void ShowLastScores()
        {
            Debug.Log("[LastScoreController] ShowLastScores.");
            if (LevelManager.currentLevelIndex > LevelManager.LastLevelIndex)
            {
                this.GetTop10Scores();
            }

            if (LevelManager.currentLevelIndex > 1)
            {
                LevelData levelN1 = LevelManager.GetInstance().getLevelN(LevelManager.currentLevelIndex - 1);
                LevelData levelN2 = LevelManager.GetInstance().getLevelN(LevelManager.currentLevelIndex - 2);
                lastScoreN1text.text = levelN1.lastScore.ToString();
                lastScoreN2text.text = levelN2.lastScore.ToString();
            }
            if (LevelManager.currentLevelIndex == 1)
            {

                LevelData levelN1 = LevelManager.GetInstance().getLevelN(LevelManager.currentLevelIndex - 1);
                lastScoreN1text.text = levelN1.lastScore.ToString();
            }
        }

        // Update is called once per frame
        void Update()
        {

        }

        void GetTop10Scores()
        {
            Debug.Log("[LastScoreController] Get Top10 Scores.");
            allScore1Text.text = "Fase       Score<br>";
            allScore2Text.text = "Fase       Score<br>";
            this.endingPanel.SetActive(true);
            int last = LevelManager.LastLevelIndex;
            int firstColumn = (last + 1) / 2;
            this.scores = new string[last + 1];
            for (var i = 1; i <= last; i++)
            {
                this.scores[i] = LevelManager.GetInstance().getLevelN(i).lastScore.ToString();
                var column = i <= firstColumn ? allScore1Text : allScore2Text;
                column.text += " " + i.ToString("00") + "         " + this.scores[i] + "<br>";
            }
        }
    }
}
