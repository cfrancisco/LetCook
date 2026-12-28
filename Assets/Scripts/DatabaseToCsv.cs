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
    [SerializeField] public FileManager filePanas;

    // The configuration used in the session (*_config.json).
    private FileManager _fileConfig;
    private ProtocolRecord _protocolRecord;

    public static DatabaseToCsv _instance;

    private void Awake()
    {
        this._timestamp = this.GetTimestamp(DateTime.Now);
        this._basepath = DataExport.ResultsFolder() + this._timestamp;
        this.fileRecord = new FileManager(this._basepath + "_levels.csv");
        this.filePanas = new FileManager(this._basepath + "_panas.csv");

        this._fileConfig = new FileManager(this._basepath + "_config.json");
        this._protocolRecord = new ProtocolRecord(ProtocolSession.Config);

        this._assistant = CreateInstance<AssistentModel>();
    }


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

    public string getHeaderPanas()
    {
        return "Question 0; Answer 0; Question 1; Answer 1; Question 2; Answer 2; Question 3; Answer 3; Question 4; Answer 4;";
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
        if (this._assistant != null)
        {

            Debug.Log("[getAssistantModel] @getAssistantModel " + this._assistant.getMyData());
            // _level and not the current level: the game has already moved on when this is written.
            var effective = this._assistant.EffectiveIn(this._level);
            return this._assistant.Nickname + ";" +
             effective.Speed + ";" +
             effective.SleepPercent + ";" +
             this._assistant.getGameAvailable() + ";" +
             this._assistant.personality.ToString() + ";";
        }
        return ";;;;;";
    }

    public void writeHeaderPanas(int baseIndex)
    {
        var textHeader = this.getHeaderPanas();
        this.filePanas.writeLine(textHeader);
    }

    public void writePanas(CurrentAnswer[] currentAnswers, int baseIndex)
    {
        Debug.Log("[DatabaseToCsv] Write 5 PANAS answers. ");
        var textQuestion = "";


        for (int i = 0; i < currentAnswers.Length; i++)
        {
            textQuestion += currentAnswers[i].question + ";" + currentAnswers[i].answerIndex + ";";
        }
        this.filePanas.writeLine(textQuestion);
        this.Persist();
    }

    public void writeFooterPanas()
    {
        this.filePanas.writeLine(";;;;;;;;;;");
        this.Persist();
    }

    // Keeps the CSVs in browser storage (WebGL) right after each write.
    private void Persist()
    {
        this.fileRecord.FlushToStorage();
        this.filePanas.FlushToStorage();
        this._fileConfig.FlushToStorage();
    }

    // Offers this session's CSVs for download. Called at the end of the session.
    public void DownloadResults()
    {
        DataExport.DownloadFile(this.fileRecord.FilePath);
        DataExport.DownloadFile(this.filePanas.FilePath);
        DataExport.DownloadFile(this._fileConfig.FilePath);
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
        this.writeHeader();
        this.writeLines();
        this.writeConfig();
        // The next round starts without answers, so a round without the questionnaire is
        // recorded as NA instead of repeating the previous round's answers.
        this._roundAnswers = null;
    }

    // Rewritten after each phase, so an interrupted session keeps the phases already played.
    private void writeConfig()
    {
        this._protocolRecord.AddPlayed(ProtocolSession.Config, this._level, this._assistant?.Nickname);
        this._fileConfig.replaceContent(this._protocolRecord.ToJson());
    }

    // Handlers

    public void HandleOrderDelivered(Order order, int tipCalculated)
    {
        Debug.Log("[DatabaseToCsv] HandleOrderDelivered > Current Score: " + GameManager.Score);
        this.numberOfDelivery += 1;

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


    public void setRoundAnswers(RoundAnswers answers)
    {
        Debug.Log("[DatabaseToCsv] Round questionnaire: " + (answers != null ? answers.Values() : "none"));
        this._roundAnswers = answers;
    }

}