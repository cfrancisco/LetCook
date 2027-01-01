using Undercooked.Protocol;
using UnityEngine;

namespace Undercooked.Managers
{
    /// <summary>
    /// In the phases with a delivery counter on the chef's side, a second one, equal to the one of
    /// the helper, takes the place of the two counters on the left. In the others the kitchen stays
    /// as it is in the scene.
    /// </summary>
    public class ChefDeliveryStation : MonoBehaviour
    {
        [SerializeField] private Transform deliverCountertop;
        [SerializeField] private Transform[] counters; // it is as wide as the two of them

        private void Awake()
        {
            var phase = ProtocolSession.Config.PhaseAt(LevelManager.currentLevelIndex);
            if (phase != null && phase.ChefDelivery) PutDeliverCountertop();
        }

        private void PutDeliverCountertop()
        {
            var second = Instantiate(deliverCountertop, deliverCountertop.parent);
            second.name = "DeliverCountertop (chef)";
            second.position = (counters[0].position + counters[1].position) / 2f;
            foreach (var counter in counters) counter.gameObject.SetActive(false);
        }
    }
}
