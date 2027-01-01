using Undercooked.Protocol;
using UnityEngine;

namespace Undercooked.Managers
{
    /// <summary>
    /// In the phases with lettuce, its box takes the place of the counter to the right of the red
    /// pot. In the others the kitchen stays as it is in the scene.
    /// </summary>
    public class LettuceStation : MonoBehaviour
    {
        [SerializeField] private Transform counter;
        [SerializeField] private Transform lettuceCrate;

        private void Awake()
        {
            var phase = ProtocolSession.Config.PhaseAt(LevelManager.currentLevelIndex);
            if (phase != null && phase.HasLettuce) PutCrate();
        }

        private void PutCrate()
        {
            counter.gameObject.SetActive(false);
            lettuceCrate.gameObject.SetActive(true);
        }
    }
}
