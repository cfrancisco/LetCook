using UnityEngine;
using Undercooked;
using Undercooked.Managers;
using Undercooked.Protocol;
using Undercooked.Requests;
using TMPro;

public class LoadCharacter : MonoBehaviour
{
	public GameObject[] characterPrefabs;
	public Transform spawnPoint;
	public TMP_Text label;
	public GameObject myCurrentAssistant; 

	void Awake()
	{
		if (!ProtocolSession.Config.HasAssistantAt(LevelManager.currentLevelIndex))
		{
			// The helpers of the scene start switched off and stay like that; there is nobody to ask.
			GetComponent<FollowAssistent>().enabled = false;
			GetComponent<RequestController>().enabled = false;
			label.text = "Nenhum";
			return;
		}

		characterPrefabs = AddedAssistants.AddTo(characterPrefabs);
		int selectedCharacter = PlayerPrefs.GetInt("selectedCharacter");
		//GameObject prefab = characterPrefabs[selectedCharacter];
	    //GameObject clone = Instantiate(prefab, spawnPoint.position, Quaternion.identity);
        characterPrefabs[selectedCharacter].SetActive(true);
        myCurrentAssistant = characterPrefabs[selectedCharacter];
        label.textWrappingMode = TextWrappingModes.NoWrap; // "Maria Clara" in one line
        label.text = myCurrentAssistant.GetComponent<AssistantController>().model.Nickname;
	}
}
