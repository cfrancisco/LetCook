using System.Collections;
using System.Collections.Generic;
using Undercooked.Data;
using Undercooked.Protocol;
using UnityEngine;

namespace Undercooked.Model
{
    public class Order : MonoBehaviour
    {
        private OrderData _orderData;
        private const float AlertLimitTime = 10f;
        
        public bool IsDelivered { get; private set; }
        public float RemainingTime { get; private set; }
        public float ArrivalTime { get; private set; }
        
        /// <summary>Time given to the order. It is the same every time, also after it expires.</summary>
        public float InitialRemainingTime { get; private set; }

        public OrderData OrderData => _orderData;
        public List<IngredientData> Ingredients => _orderData.ingredients;
        public float TimeRemainingWhenDelivered { get; private set; }

        private Coroutine _countdownCoroutine;
        
        public delegate void Expired(Order order);
        public event Expired OnExpired;
                
        public delegate void Delivered(Order order);
        public event Delivered OnDelivered;
        
        public delegate void AlertTime(Order order);
        public event AlertTime OnAlertTime;

        public delegate void UpdatedCountdown(float remainingTime);
        public event UpdatedCountdown OnUpdatedCountdown;

        public void Setup(OrderData orderData, OrderExpiration expiration)
        {
            // The object comes from a pool: the countdown of the previous order can't go on.
            StopCountdown();
            IsDelivered = false;
            _orderData = orderData;
            InitialRemainingTime = expiration.Seconds;
            ResetTime();
            if (expiration.Enabled)
            {
                _countdownCoroutine = StartCoroutine(CountdownCoroutine());
            }
        }

        private void ResetTime()
        {
            ArrivalTime = Time.time;
            RemainingTime = InitialRemainingTime;
        }

        public void StopCountdown()
        {
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }
        }

        // An order that expires stays on the panel and starts again.
        private IEnumerator CountdownCoroutine()
        {
            while (true)
            {
                while (RemainingTime > AlertLimitTime)
                {
                    RemainingTime -= Time.deltaTime;
                    OnUpdatedCountdown?.Invoke(RemainingTime);
                    yield return null;
                }

                OnAlertTime?.Invoke(this);

                while (RemainingTime > 0)
                {
                    RemainingTime -= Time.deltaTime;
                    OnUpdatedCountdown?.Invoke(RemainingTime);
                    yield return null;
                }

                OnExpired?.Invoke(this);
                ResetTime();
            }
        }

        public void SetOrderDelivered()
        {
            TimeRemainingWhenDelivered = RemainingTime;
            IsDelivered = true;
            StopCountdown();
            OnDelivered?.Invoke(this);
        }
        
    }
}
