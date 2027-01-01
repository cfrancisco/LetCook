using UnityEngine;
using Undercooked.Data;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Undercooked.Managers;
using UnityEngine.Assertions;
using TMPro;
using Undercooked.Protocol;

public class TutorialManager : MonoBehaviour
{
    [Header("Tutorial")]
	public GameObject[] popUps;
    public GameObject backgroundScene;
    [SerializeField] private int popUpIndex;
    public float waitTime = 2f;
    static public bool isOrderShown = false;
    static public bool isTomateSettedOnTable = false;
    static public bool wasCutted = false;
    static public bool isCutting = false;
    static public int isCooking = 0;
    static public bool isReady = false;
    static public bool isPlateOnTable = false;
    static public bool isDelivering = false;
    static public bool wasDeliver = false;

 
    [Header("Managers")]
    [SerializeField] private OrderManager orderManager;

    [Header("Input")]
    [SerializeField] private PlayerInput playerInput;
    private InputAction _moveAction; 

    private bool _hasAssistant = true;

    private void Awake()
    {
         #if UNITY_EDITOR
            Assert.IsNotNull(orderManager);
            Assert.IsNotNull(popUps);
            Assert.IsNotNull(backgroundScene);
        #endif
        _moveAction = playerInput.currentActionMap["Move"];
          
    }

    private void Start()
    {

        TutorialManager.isTomateSettedOnTable = false;
        TutorialManager.wasCutted = false;
        TutorialManager.isCutting = false;
        TutorialManager.isReady = false;
        TutorialManager.isPlateOnTable = false;
        TutorialManager.isDelivering = false;
        TutorialManager.wasDeliver = false;
        TutorialManager.isCooking = 0;
        this.popUpIndex = 0;
        this.waitTime = 8f;

        LevelData currentLevel = LevelManager.GetInstance().getCurrentLevel();   
        _moveAction.performed += checkArrows;
        if (!ProtocolSession.Config.HasAssistantAt(LevelManager.currentLevelIndex)) this.UseTipsWithoutAssistant();
        if (ProtocolSession.Config.PhaseAt(LevelManager.currentLevelIndex)?.ChefDelivery == true) this.UseTipOfTheChefDelivery();

        if (currentLevel.levelIndex == 0)
        {
            Debug.Log("[TutorialManager] Tutorial started.");
            this.backgroundScene.SetActive(true);
            popUps[this.popUpIndex].SetActive(true); 
        }
        else
        {
            _moveAction.performed -= checkArrows;
        }

    }


    /// <summary>In a training without a helper, the chef does what the tips told the helper to do.</summary>
    public void UseTipsWithoutAssistant()
    {
        this._hasAssistant = false;
        this.SetTip(2, "Pegue um tomate, passe pela abertura à esquerda e coloque na tábua (tecla ESPAÇO)");
        this.SetTip(3, "Corte o tomate (tecla ESPAÇO)");
        this.SetTip(7, "Pronto! Use o prato para retirar a comida e leve ao balcão de entrega, do outro lado.");
    }

    /// <summary>With a delivery counter on his side, the chef doesn't need to ask for the delivery.</summary>
    public void UseTipOfTheChefDelivery()
    {
        this.SetTip(7, "Pronto! Use o prato para retirar a comida e leve ao balcão de entrega do seu lado.");
    }

    private void SetTip(int index, string text)
    {
        popUps[index].GetComponent<TextMeshProUGUI>().text = text;
    }

    public void Init()
    {   
        // Starts with order been shown. 
        LevelData currentLevel = LevelManager.GetInstance().getCurrentLevel();   

        if (currentLevel.levelIndex == 0)
        {
            this.orderManager.TrySpawnFirstOrder();
            TutorialManager.isOrderShown = true;
        }
    }


    void Update()
    {
        LevelData currentLevel = LevelManager.GetInstance().getCurrentLevel();   
        if (currentLevel.levelIndex != 0)
            return;

        switch (this.popUpIndex)
        {
            
            case 0:
                this.wasOrderShown();
                break;
            case 1:
                //this.checkArrows();
                break;
            case 2:
                this.isTomateOverTable();
                break;
            case 3:
                // The tip to ask for help stays until the tomato is cut, because the helper may refuse.
                this.cutTomatoCutted();
                break;
            case 4:
                this.addSlicesToCook();
                break;
            case 5:
                this.doItAgain();
                break;
            case 6:
                this.waitingBeMealReady();
                break;
            case 7:
               this.takeOffMealFromOven();
                break;
            case 8:
               this.requestAssistantToDeliverMeal();
                break;
            case 9:
                this.waitingDelivery();
                break;
            case 10:
               this.waitTime = 4f; // FIX THIS
               this.congratz();
                break;
            case 11:
               this.letsPlay();
                break;
            default:
                break;
        }
    }


    public void wasOrderShown()
    {
        if (TutorialManager.isOrderShown)
        {
            if(this.waitTime <= 0)
                this.NextPopup();
            else
                this.waitTime -= Time.deltaTime;
        }
    }


    public void isTomateOverTable()
    {
        if (TutorialManager.isTomateSettedOnTable)
        {
            this.NextPopup();
        }
    }

    public void cutTomatoCutted()
    {
        if (TutorialManager.wasCutted)
        {
            this.NextPopup();
        }
    }

    public void doItAgain()
    {
        if (TutorialManager.isCooking == 2)
        {
            this.NextPopup();
        }
    }

    public void addSlicesToCook()
    {
        if (TutorialManager.isCooking == 1)
        {
            this.NextPopup();
        }
    }

    public void waitingBeMealReady()
    {
        if (TutorialManager.isReady)
        {
            this.NextPopup();
        }
    }

    public void takeOffMealFromOven()
    {
        if (TutorialManager.wasDeliver)
        {
            // The chef delivered it. Nobody has to ask for that: the next two tips are skipped.
            popUps[this.popUpIndex].SetActive(false);
            this.popUpIndex += 2;
            this.NextPopup();
            return;
        }
        if (!this._hasAssistant) return;

        if (TutorialManager.isPlateOnTable && TutorialManager.isReady)
        {
            this.NextPopup();
        }
    }


    public void requestAssistantToDeliverMeal()
    {
        if (TutorialManager.isDelivering)
        {
            this.NextPopup();
        }
    }

    
     public void waitingDelivery()
    {
        if (TutorialManager.wasDeliver)
        {
            this.NextPopup();
        }
    }
    public void congratz()
    {
        if(this.waitTime <= 0)
            this.NextPopup();
        else
            this.waitTime -= Time.deltaTime;
    }

    public void letsPlay()
    {
      this.backgroundScene.SetActive(false);
    }

    public void waitingAssistentAction()
    {
         if(waitTime <= 0)
                this.NextPopup();
            else
                waitTime -= Time.deltaTime;
    }

    public void checkArrows(InputAction.CallbackContext context)
    {
        if (this.popUpIndex == 1)
        {
            Debug.Log("[TutorialManager] Player moved using arrows.");
            _moveAction.performed -= checkArrows;
            this.NextPopup();
        }

/*       if (Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.A)|| Input.GetKeyDown(KeyCode.D)|| Input.GetKeyDown(KeyCode.S)|| Input.GetKeyDown(KeyCode.W))
       {
        if(waitTime <= 0)
        {
            _moveAction.performed -= checkArrows;
            this.NextPopup();
        }
        else
            waitTime -= Time.deltaTime;*/
       //}
    }

    public void NextPopup()
    {
        popUps[this.popUpIndex].SetActive(false);
        this.popUpIndex++;
    
        Debug.Log("[TutorialManager] Tutorial Next Step: "+ this.popUpIndex);
            
        if (this.popUpIndex < popUps.Length)
            popUps[this.popUpIndex].SetActive(true);
    }


}