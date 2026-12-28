using UnityEngine;
using UnityEngine.Assertions;
using System.IO;
using System;
using System.Collections.Generic;
using Undercooked.UI;

namespace Undercooked
{
    public class SamHandler : MonoBehaviour
    {
        [Header("Mood")]
        [SerializeField] private GameObject _joystickValenceMood;
        [SerializeField] private GameObject _joystickArousalMood;

        [SerializeField] private Rect boundsValence;
        [SerializeField] private Rect boundsArousal;

        [SerializeField] private int valenceValue = -1;
        [SerializeField] private int arousalValue = -1;

        void Awake()
        {
            Assert.IsNotNull(_joystickValenceMood);
            Assert.IsNotNull(_joystickArousalMood);
        }

        private void Start()
        {
            Debug.Log("[SamHandler] Open SAM Painel.");
            Time.timeScale = 1;

        }

        public void SendDataToDatabase()
        {
            DatabaseToCsv.GetInstance().setSam(this.arousalValue, this.valenceValue);
            MenuPanelUI.SendEmojigridToDatabase();
        }



        public int calculateX_Sam(float rawValue)
        {
            float minY = 500;
            float maxY = 1400;
            float fixedValue = ((rawValue - minY) / (maxY - minY)) * 100;
            fixedValue = fixedValue / 10; // 10 spcaes
            if (fixedValue < 1) fixedValue = 1;
            if (fixedValue > 9) fixedValue = 9;
            return Convert.ToInt32(fixedValue);
        }

        // Update is called once per frame
        private void Update()
        {
            // boundsArousal / boundsValence and calculateX_Sam are in design space
            // (1920x1080, origin bottom-left). See DesignSpaceInput.
            Vector2 screenPoint = Input.mousePosition;
            bool inCanvas = DesignSpaceInput.TryScreenToDesign(this, screenPoint, out Vector2 designPoint);
            bool overArousal = inCanvas && boundsArousal.Contains(designPoint);
            bool overValence = inCanvas && boundsValence.Contains(designPoint);

            PointerCursor.SetHover(this, overArousal || overValence);

            if (Input.GetMouseButton(0) && overArousal)
            {
                DesignSpaceInput.MoveToScreenPoint(this._joystickArousalMood.transform, screenPoint);

                this.arousalValue = calculateX_Sam(designPoint.x);
                Debug.Log("[DatabaseToCsv] Arousal ->>>> (" + designPoint.x + "): " + this.arousalValue);
            }

            if (Input.GetMouseButton(0) && overValence)
            {
                DesignSpaceInput.MoveToScreenPoint(this._joystickValenceMood.transform, screenPoint);
                Debug.Log("[DatabaseToCsv] Valence ->>>> (" + designPoint.x + ")");

                this.valenceValue = calculateX_Sam(designPoint.x);
            }

        }

        private void OnDisable()
        {
            PointerCursor.SetHover(this, false);
        }
    }
}
