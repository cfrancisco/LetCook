using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Protocol;
using UnityEngine;
using Undercooked; 

namespace Undercooked 
{
    
    [CreateAssetMenu(fileName = "AssistentData", menuName = "AssistentData", order = 1)]

public class AssistentModel : ScriptableObject
{
    
    public string Nickname; 

    public PersonalityType personality;
    
    public float movementSpeed = 1f;

    public float probalityToSleep = 0.3f;

    public int AssistentIndex; 

    [SerializeField] private int _gamesAvailable;
  
    public int getGameAvailable()
    {
     //  Debug.Log("getGameAvailable: "+ MainDatabase.LifeManager.GetInstance().GetLives(this.AssistentIndex).ToString());
        return MainDatabase.LifeManager.GetInstance().GetLives(this.AssistentIndex); 
    }

    public void reduceOneGame(){
       if (this.getGameAvailable() > 0)
       {
            MainDatabase.LifeManager.GetInstance().reduceOneGame(this.AssistentIndex);
       }
    } 


    /// <summary>
    /// The values used in that level. They come from the session's configuration and never
    /// change this asset. A model the configuration doesn't know (the empty one recorded before
    /// any assistant is chosen) keeps its own values.
    /// </summary>
    public AssistantConfig EffectiveIn(int levelIndex)
    {
        return ProtocolSession.Config.AssistantAt(this.Nickname, levelIndex) ??
            new AssistantConfig(this.Nickname, this._gamesAvailable, this.movementSpeed, this.probalityToSleep,
                DefaultChopSeconds, this.FaceOfPersonality());
    }

    // The same as processTime in the IngredientData assets.
    private const float DefaultChopSeconds = 3f;

    public string getMyData(){
        var effective = this.EffectiveIn(LevelManager.currentLevelIndex);
        return this.Nickname+";"+effective.Speed+";"+
        effective.SleepPercent+";"+
        this.personality.ToString()+";";
    } 

    public bool nextShouldHelp(){
        int randomIndex = Random.Range(0, 100);
        int sleepPercent = this.EffectiveIn(LevelManager.currentLevelIndex).SleepPercent;
        Debug.Log("[Assistant] % to Sleep: "+sleepPercent);

   
         Debug.Log("[Assistant] @getAssistantModel "+this.getMyData());
      //  if (this._assistant.Nickname)
   
        // randomIndex is 0..99 (100 values). Sleep on 0..(100p - 1) -> exactly p.
        // The old test (randomIndex > p*100) slept on 0..100p, i.e. p + 0.01 (e.g. 61% instead of 60%).
        bool willHelp = false;
        if (randomIndex >= sleepPercent)
            willHelp = true;

        Debug.Log("[Assistant] Will the Assistant Help? "+willHelp);
        return willHelp;
    }
        
    public ResponseType getFaceBasedPersona()
    {
        return this.EffectiveIn(LevelManager.currentLevelIndex).HelpFace;
    }

    /// <summary>The model of a helper added in the configuration, who has no asset.</summary>
    public static AssistentModel Of(AssistantConfig added, int index)
    {
        var model = CreateInstance<AssistentModel>();
        model.Nickname = added.Name;
        model.AssistentIndex = index;
        // The opposite of FaceOfPersonality: the personality column of the CSV follows the same rule
        // for every helper.
        model.personality = added.HelpFace == ResponseType.Happy ? PersonalityType.Good
            : added.HelpFace == ResponseType.Confused ? PersonalityType.Neutral
            : PersonalityType.Bad;
        return model;
    }

    private ResponseType FaceOfPersonality()
    { 
        ResponseType response;

        switch (personality)
        {
            case PersonalityType.Good:
                response = ResponseType.Happy;
                break;
            case PersonalityType.Neutral:
                response = ResponseType.Confused;
                break;
            case PersonalityType.Bad:
                response = ResponseType.Angry;
                break;
            default:
                response = ResponseType.Angry;
                break;
        }
        return response; 
    }
        

}
}