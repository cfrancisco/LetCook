using Undercooked.Protocol;
using UnityEngine;

// NB: the asset is created only once because it contains a singleton,
// so we remove the capability of creating others commenting out "CreateAssetMenu" 
// [CreateAssetMenu(menuName = "MainDatabase")]

namespace Undercooked 
{
    public class MainDatabase : ScriptableObject
    {
        // NB: ScriptableObject Singleton needed for Serialization
        // even during play mode recompiles
        public class LifeManager : ScriptableObject
        {

            private static LifeManager _instance;
            public int[] dataFromAassistants = new int[5];

            public static LifeManager GetInstance()
            {
                if (!_instance)
                {
                    // NB: FindObjectOfType is used to retrieve the instance
                    // when play mode recompiles
                    _instance = FindObjectOfType<LifeManager>();
                }
                if (!_instance)
                {
                    // NB: create the Singleton, and initialise its values
                    _instance = CreateInstance<LifeManager>();
                    for (int i = 0; i < ProtocolConfig.AssistantNames.Length; i++)
                    {
                        _instance.dataFromAassistants[i] =
                            ProtocolSession.Config.AssistantAt(ProtocolConfig.AssistantNames[i], 0).Games;
                    }
                }
                return _instance;
            }

            /// <summary>The next session starts again with every game of every assistant.</summary>
            public static void EndSession()
            {
                if (_instance)
                {
                    // Immediate, because GetInstance would still find an instance waiting to be destroyed.
                    DestroyImmediate(_instance);
                }
                _instance = null;
            }

            public  int GetLives(int index)
            {
                // Debug.Log("GetLives: "+ index.ToString());
                return this.dataFromAassistants[index];
            }

            public  void SetLives(int index, int number)
            {
                Debug.Log("SetLives: "+index.ToString());
                this.dataFromAassistants[index] = number;
            }

            public  void reduceOneGame(int index)
            {
                Debug.Log("[Select Assistant] Reduced one game in Assistant with index "+index.ToString());
                this.dataFromAassistants[index]--;
            }

        }
     
    }
}