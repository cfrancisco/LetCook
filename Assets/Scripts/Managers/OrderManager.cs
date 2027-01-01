using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Undercooked.Data;
using Undercooked.Model;
using Undercooked.Protocol;
using Undercooked.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Undercooked.Managers
{
    public class OrderManager : MonoBehaviour
    {

        [SerializeField] private LevelData currentLevel;
        [SerializeField] private Order orderPrefab;
        [SerializeField] private OrdersPanelUI ordersPanelUI;

        private readonly List<Order> _orders = new List<Order>();
        private readonly Queue<Order> _poolOrders = new Queue<Order>();

        private readonly List<OrderData> _dishes = new List<OrderData>();
        private PhaseConfig _phase;
        private WaitForSeconds _intervalBetweenDropsWait;
        private bool _isGeneratorActive;
        private Coroutine _generatorCoroutine;
        
        public delegate void OrderSpawned(Order order);
        public static event OrderSpawned OnOrderSpawned;

        public delegate void OrderExpired(Order order);
        public static event OrderExpired OnOrderExpired;
        
        public delegate void OrderDelivered(Order order, int tipCalculated);
        public static event OrderDelivered OnOrderDelivered;

        private Order GetOrderFromPool()
        {
            return _poolOrders.Count > 0 ? _poolOrders.Dequeue() : Instantiate(orderPrefab, transform);
        }
        
        public void Init(LevelData levelData, PhaseConfig phase)
        {
            currentLevel = levelData;
            _phase = phase;
            _orders.Clear();
            _dishes.Clear();
            _dishes.AddRange(levelData.orders);
            if (phase.HasLettuce) _dishes.Add(Resources.Load<OrderData>("OrderData_LettuceSalad"));
            _intervalBetweenDropsWait = new WaitForSeconds(phase.OrderIntervalSeconds);
            _isGeneratorActive = true;
            _generatorCoroutine = StartCoroutine(OrderGeneratorCoroutine());
        }

        private void PauseOrderGenerator()
        {
            _isGeneratorActive = false;
            if (_generatorCoroutine != null)
            {
                StopCoroutine(_generatorCoroutine);
            }
        }

        private void ResumeIfPaused()
        {
            _isGeneratorActive = true;
            _generatorCoroutine ??= StartCoroutine(OrderGeneratorCoroutine());
        }
        
        public void StopAndClear()
        {
            PauseOrderGenerator();
            _generatorCoroutine = null;
            // Otherwise an order could still expire, and take points, while the participant
            // answers the questionnaire: the score is only recorded after it.
            foreach (var order in _orders)
            {
                order.StopCountdown();
            }
            _orders.Clear();
            
            Debug.Log("[OrderManager] StopAndClear");
        }

        private IEnumerator OrderGeneratorCoroutine()
        {
            while (_isGeneratorActive)
            {
                TrySpawnOrder();
                yield return _intervalBetweenDropsWait;    
            }
        }

        private void TrySpawnOrder()
        {
            if (_orders.Count < _phase.MaxConcurrentOrders)
            {
                var order = GetOrderFromPool();
                if (order == null)
                {
                    Debug.LogWarning("[OrderManager] Couldn't pick an Order from pool", this);
                    return;
                }
                
                order.Setup(GetRandomOrderData(), _phase.Expiration);
                _orders.Add(order);
                SubscribeEvents(order);
                OnOrderSpawned?.Invoke(order);
            }
        }

        public void TrySpawnFirstOrder()
        {
            var order = Instantiate(orderPrefab, transform);
            order.Setup(GetFirstOrderData(), _phase.Expiration);
            _orders.Add(order);
            SubscribeEvents(order);
            OnOrderSpawned?.Invoke(order);
        }

        private static void SubscribeEvents(Order order)
        {
            order.OnDelivered += HandleOrderDelivered;
            order.OnExpired += HandleOrderExpired;
        }
        
        private static void UnsubscribeEvents(Order order)
        {
            order.OnDelivered -= HandleOrderDelivered;
            order.OnExpired -= HandleOrderExpired;
        }

        private static void HandleOrderDelivered(Order order)
        {
            // Debug.Log("[OrderManager] HandleOrderDelivered");
        }
        
        private static void HandleOrderExpired(Order order)
        {
            // Debug.Log("[OrderManager] HandleOrderExpired");
            OnOrderExpired?.Invoke(order);
        }

        private void DeactivateSendBackToPool(Order order)
        {
            order.SetOrderDelivered();
            UnsubscribeEvents(order);
            _orders.RemoveAll(x => x.IsDelivered);
            _poolOrders.Enqueue(order);
        }

        private OrderData GetRandomOrderData()
        {
            // Every dish has the same chance.
            var randomIndex = Random.Range(0, _dishes.Count);
            return Instantiate(_dishes[randomIndex]);
        }

        private OrderData GetFirstOrderData()
        {
            return Instantiate(currentLevel.orders[0]);
        }

        
        public void CheckIngredientsMatchOrder(List<Ingredient> ingredients, bool byAssistant)
        {
            if (ingredients == null) return;
            List<IngredientType> plateIngredients = ingredients.Select(x => x.Type).ToList();

            // orders are checked by arrival order (arrivalTime is reset when order expires)
            List<Order> orderByArrivalNotDelivered = _orders
                .Where(x => x.IsDelivered == false)
                .OrderBy(x => x.ArrivalTime).ToList();
            
            for (int i = 0; i < orderByArrivalNotDelivered.Count; i++)
            {
                var order = orderByArrivalNotDelivered[i];

                List<IngredientType> orderIngredients = order.Ingredients.Select(x => x.type).ToList();

                if (plateIngredients.Count != orderIngredients.Count) continue;
        
                var intersection = plateIngredients.Except(orderIngredients).ToList();
                
                if (intersection.Count != 0) continue; // doesn't match any plate
                
                var tip = _phase.BonusFor(order.RemainingTime, order.InitialRemainingTime);
                DeactivateSendBackToPool(order);
                order.DeliveredByAssistant = byAssistant;
                OnOrderDelivered?.Invoke(order, tip);
                ordersPanelUI.RegroupPanelsLeft();
                return;
            }
        }
    }
    
}
