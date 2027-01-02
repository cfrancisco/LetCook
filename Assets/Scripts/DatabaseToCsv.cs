using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System;
using Undercooked.Requests;
using Undercooked;
using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Protocol;
using Undercooked.Questionnaire;

public class DatabaseToCsv : ScriptableObject
{
    private const int MaxNumberOfRequests = 10;
    [SerializeField] public int _level = -1;
    [SerializeField] public AssistentModel _assistant;

    [SerializeField] public int totalScore = 0;
    [SerializeField] public int numberOfDelivery = 0;

    // Answers of the questionnaire after the emojigrid (EAPB + round questions).
    // Null until the participant sends it; written once, then cleared (NA if missing).
    private RoundAnswers _roundAnswers;

    [SerializeField] private List<RequestMade> _requestsMade = new List<RequestMade>(MaxNumberOfRequests);
    [SerializeField] public float _posx = 0;
    [SerializeField] public float _posy = 0;

    [SerializeField] public string _timestamp = "";

    [SerializeField] public string _basepath = "";

    // Last emojigrid answer (-50..50 per axis) and whether the participant clicked the grid
    // since the last record. Without a click the CSV gets EmojiGridNoAnswer instead of numbers.
    [SerializeField] public Vector2Int lastEmojiGrid;
    [SerializeField] public bool hasEmojiGridAnswer = false;
    [SerializeField] public bool _hasEmotionFeedback = false;
    public const string EmojiGridNoAnswer = EmojiGridMath.NoAnswer;

    [SerializeField] public FileManager fileRecord;

    // The configuration used in the session (*_config.json).
    private FileManager _fileConfig;
    private ProtocolRecord _protocolRecord;
    // The plates of the phase, in the order they were delivered.
    private readonly List<(IngredientType Dish, bool ByAssistant)> _deliveries = new List<(IngredientType, bool)>();

    // Added to the names of the files, so nobody mixes them with the data of the study.
    public const string TestPrefix = "teste_";
    public const string IncompletePrefix = "incompleta_";

    private bool _hasRecords;

    public static DatabaseToCsv _instance;

    private void Awake()
    {
        this._timestamp = this.GetTimestamp(DateTime.Now);
        bool isTest = LevelManager.IsTestPhase || ProtocolSession.IsDraft;
        this._basepath = UnusedPath(DataExport.ResultsFolder() + (isTest ? TestPrefix : "") + this._timestamp);
        this.fileRecord = new FileManager(this._basepath + "_levels.csv");

        this._fileConfig = new FileManager(this._basepath + "_config.json");
        this._protocolRecord = new ProtocolRecord(ProtocolSession.Config, isTest);

        this._assistant = CreateInstance<AssistentModel>();
    }

    // Two sessions can start in the same minute, and each one needs its own file.
    private static string UnusedPath(string path)
    {
        string unused = path;
        for (int i = 2; File.Exists(unused + "_levels.csv"); i++) unused = path + "_" + i;
        return unused;
    }

    /// <summary>True from the first questionnaire until the session ends.</summary>
    public static bool IsSessionOpen => _instance;

    /// <summary>True once something was written in the file of the session.</summary>
    public static bool HasRecords => _instance && _instance._hasRecords;

    public static DatabaseToCsv GetInstance()
    {
        if (!_instance)
        {
            // NB: FindObjectOfType is used to retrieve the instance
            // when play mode recompiles
            _instance = FindObjectOfType<DatabaseToCsv>();
        }
        if (!_instance)
        {
            // NB: create the Singleton, and initialise its values
            _instance = CreateInstance<DatabaseToCsv>();
            _instance.Start();
        }
        return _instance;
    }

    /// <summary>
    /// Forgets this session. The next participant gets a new instance, with a new file, the next
    /// time GetInstance is called. The files already written stay where they are.
    /// </summary>
    public static void EndSession()
    {
        if (_instance)
        {
            OrderManager.OnOrderDelivered -= _instance.HandleOrderDelivered;
            // Immediate, because GetInstance would still find an instance waiting to be destroyed.
            DestroyImmediate(_instance);
        }
        _instance = null;
    }


    public void Start()
    {
        this.CleanLevel();
        OrderManager.OnOrderDelivered += HandleOrderDelivered;
        Debug.Log("[DatabaseToCsv] Starting storage.");
    }

    public void CleanLevel()
    {
        Debug.Log("[DatabaseToCsv] Cleaning Level.");
        this.totalScore = 0;
        this.numberOfDelivery = 0;
        this._deliveries.Clear();
        this._requestsMade.Clear();
    }

    public String GetTimestamp(DateTime value)
    {
        return value.ToString("dd-MM-yyyy_HH-mm");
    }

    public string getLevel()
    {
        return this._level.ToString() + ";";
    }


    public string getHeaderLevel()
    {
        return "level;";
    }

    public string getHeaderDelivery()
    {
        return "totalScore;numberOfDelivery;";
    }

    public string getHeaderAssistantModel()
    {
        return "nickname;movement Speed;probality To Sleep;games Available;personality;";
    }

    public string getHeaderRequests()
    {
        return "timestamp Start;timestamp End;action Requested;faceShown;Was Realized;";
    }

    public string getHeaderRoundQuestions()
    {
        return RoundAnswers.Header();
    }

    public string getHeaderEmotion()
    {
        return "EmojiGrid After Round(X);EmojiGrid After Round(Y);";
    }

    /*
    *
    *
    */
    public string getEmotion()
    {
        return EmojiGridMath.ToCsvCells(this._hasEmotionFeedback, this._posx, this._posy);
    }

    public string getRoundQuestions()
    {
        return this._roundAnswers != null ? this._roundAnswers.Values() : RoundAnswers.EmptyValues();
    }

    public string getDelivery()
    {
        return this.totalScore.ToString() + ";" + this.numberOfDelivery.ToString() + ";";
    }


    public string getAssistantModel()
    {
        // Before the first helper is chosen, and in the phases without one, the columns stay empty.
        if (this._assistant != null && !string.IsNullOrEmpty(this._assistant.Nickname))
        {

            Debug.Log("[getAssistantModel] @getAssistantModel " + this._assistant.getMyData());
            // _level and not the current level: the game has already moved on when this is written.
            var effective = this._assistant.EffectiveIn(this._level);
            return this._assistant.Nickname + ";" +
             // Always with a point: a phase can use 2.5, and a computer in Portuguese would write 2,5.
             effective.Speed.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";" +
             effective.SleepPercent + ";" +
             this._assistant.getGameAvailable() + ";" +
             this._assistant.personality.ToString() + ";";
        }
        return ";;;;;";
    }

    // Keeps the files in browser storage (WebGL) right after each write, and then sends them whole
    // to the results server.
    private void Persist()
    {
        this.fileRecord.FlushToStorage();
        this._fileConfig.FlushToStorage();
        if (this._hasRecords) ResultsUpload.Send(File.ReadAllText(this.fileRecord.FilePath), File.ReadAllText(this._fileConfig.FilePath));
    }

    /// <summary>Shows the code of the participant, before the first questionnaire.</summary>
    public void ShowParticipantCode()
    {
        ResultsUpload.ShowCode(this._protocolRecord.ParticipantCode);
    }

    /// <summary>Shows whether the answers arrived and, at the end, the button of the questionnaire.</summary>
    public void ShowEndPanel(bool finished)
    {
        ResultsUpload.ShowEnd(this._protocolRecord.ToJson(), finished);
    }

    // Offers this session's files for download. Called when the session ends (complete) or when
    // the participant leaves before that.
    public void DownloadResults(bool complete = true)
    {
        if (complete)
        {
            this._protocolRecord.MarkComplete();
            this._fileConfig.replaceContent(this._protocolRecord.ToJson());
            this.Persist();
        }
        this.Download(this.fileRecord, complete);
        this.Download(this._fileConfig, complete);
    }

    private void Download(FileManager file, bool complete)
    {
        DataExport.DownloadFile(file.FilePath, complete ? null : IncompletePrefix + Path.GetFileName(file.FilePath));
    }

    // Writers

    public void writeLines()
    {
        this.totalScore = GameManager.Score;
        Debug.Log("[DatabaseToCsv] ---- Final Score: " + GameManager.Score);

        string prefix = this.getLevel() + this.getAssistantModel() + this.getDelivery() + this.getEmotion() + this.getRoundQuestions();


        // There wasn't any request delivered.
        if (this._requestsMade.Count == 0)
        {
            this.fileRecord.writeLine(prefix);
        }
        else
        {
            TextWriter w = this.fileRecord.getWriter();
            // one line for each request realized
            for (int i = 0; i < this._requestsMade.Count; i++)
            {
                RequestMade requestmd = this._requestsMade[i];

                var wasRealized = "yes";
                if (requestmd._faceShown.ToString() == "Sleepy")
                    wasRealized = "no";

                string line = requestmd._timestampStart + ";" +
                requestmd._timestampEnd + ";" +
                requestmd._actionRealized.ToString() + ";" +
                requestmd._faceShown.ToString() + ";" +
                wasRealized + ";";

                w.WriteLine(prefix + line);
            }
            w.Close();
        }

    }


    public void writeHeader()
    {
        string header = this.getHeaderLevel() + this.getHeaderAssistantModel() +
        this.getHeaderDelivery() + this.getHeaderEmotion() + this.getHeaderRoundQuestions() + this.getHeaderRequests();
        this.fileRecord.writeLine(header);
    }

    public void writeCSV()
    {
        if (!this._hasRecords) this.writeHeader();
        this._hasRecords = true;
        this.writeLines();
        this.writeConfig();
        // Each round is kept in browser storage (WebGL) right away.
        this.Persist();
        // The next round starts without answers, so a round without the questionnaire is
        // recorded as NA instead of repeating the previous round's answers.
        this._roundAnswers = null;
    }

    // Rewritten after each phase, so an interrupted session keeps the phases already played.
    private void writeConfig()
    {
        this._protocolRecord.AddPlayed(ProtocolSession.Config, this._level, this._assistant?.Nickname, this._deliveries);
        this._fileConfig.replaceContent(this._protocolRecord.ToJson());
    }

    // Handlers

    public void HandleOrderDelivered(Order order, int tipCalculated)
    {
        Debug.Log("[DatabaseToCsv] HandleOrderDelivered > Current Score: " + GameManager.Score);
        this.numberOfDelivery += 1;
        if (order != null)
        {
            RecentDeliveries.Add(order.Dish);
            this._deliveries.Add((order.Dish, order.DeliveredByAssistant));
        }

        Debug.Log("[DatabaseToCsv] HandleOrderDelivered > " + this._assistant.getMyData());
    }

    // Setters

    public void setEmotionFeedback()
    {
        this._hasEmotionFeedback = this.hasEmojiGridAnswer;
        this._posx = this.lastEmojiGrid.x;
        this._posy = this.lastEmojiGrid.y;
        // The next round starts without an answer, so a round without a click is recorded
        // as EmojiGridNoAnswer instead of repeating the previous round's value.
        this.hasEmojiGridAnswer = false;
        Debug.Log("[DatabaseToCsv] Storing Emotion Feedback: " +
            (this._hasEmotionFeedback ? "X(" + this._posx + "), Y(" + this._posy + ")" : "no click"));

    }

    public void setCurrentLevel(int level)
    {
        this._level = level;
    }

    public void setAssistant(AssistentModel assistant)
    {
        Debug.Log("setAssistant");
        this._assistant = assistant;
        this.getAssistantModel();
        Debug.Log("[setAssistant] @getAssistantModel " + this._assistant.getMyData());
    }

    /// <summary>The next phase has no helper: nobody's name or values go to the files.</summary>
    public void setNoAssistant()
    {
        this._assistant = CreateInstance<AssistentModel>();
    }

    public void setRequestMade(RequestMade lastOperation)
    {
        this._requestsMade.Add(lastOperation);
    }



    // Called by EmojiGridHandler while the grid is clicked; the value is already -50..50.
    public void setLastEmojiGrid(Vector2Int gridValue)
    {
        this.lastEmojiGrid = gridValue;
        this.hasEmojiGridAnswer = true;
    }


    // Each time the grid opens the participant has to click it again.
    public void clearEmojiGridAnswer()
    {
        this.hasEmojiGridAnswer = false;
    }

    public void setRoundAnswers(RoundAnswers answers)
    {
        Debug.Log("[DatabaseToCsv] Round questionnaire: " + (answers != null ? answers.Values() : "none"));
        this._roundAnswers = answers;
    }

}