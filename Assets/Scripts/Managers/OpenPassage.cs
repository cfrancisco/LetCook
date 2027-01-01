using System.Linq;
using Undercooked.Appliances;
using Undercooked.Protocol;
using UnityEngine;

namespace Undercooked.Managers
{
    /// <summary>
    /// On the row of counters that divides the kitchen. In the phases with the open passage, the
    /// purple counters on the left go away and the chef can walk to the other side.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class OpenPassage : MonoBehaviour
    {
        public const int RemovedCounters = 2;

        private void Awake()
        {
            var phase = ProtocolSession.Config.PhaseAt(LevelManager.currentLevelIndex);
            if (phase != null && phase.OpenPassage) Open();
        }

        private void Open()
        {
            var purple = GetComponentsInChildren<Countertop>().Where(c => c.isMiddle)
                .OrderBy(c => c.transform.position.x).ToArray();
            foreach (var counter in purple.Take(RemovedCounters)) counter.gameObject.SetActive(false);

            // One collider covers the whole row: it now starts at the first counter that stays.
            var row = GetComponent<BoxCollider>();
            float right = row.center.x + row.size.x / 2f;
            float left = transform.InverseTransformPoint(purple[RemovedCounters].transform.position).x - 0.5f;
            row.center = new Vector3((left + right) / 2f, row.center.y, row.center.z);
            row.size = new Vector3(right - left, row.size.y, row.size.z);
        }
    }
}
