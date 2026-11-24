using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UiControl : MonoBehaviour, IIniBrain
{
    Image _healthBar;
    Image _shieldBar;
    Transform _healthBarTransform;
    TextMeshProUGUI _numDisplay;
    Transform _numDisplayTransform;

    public Brain Br
    {
        get => _br;
        set
        {
            _br = value;
            _screenCenter = new Vector3(Screen.width, Screen.height, 0) * 0.5f;
            if (showHealthBar)
            {
                _healthBar = Instantiate(Ga.me.uiManager.healthBarPrefab, Ga.me.uiManager.barContainer).GetComponent<Image>();
                _healthBarTransform = _healthBar.transform;
                _shieldBar = _healthBarTransform.GetChild(0).GetComponent<Image>();
            }
            if (showPointerOffScreen)
            {
                _pointer = Instantiate(Ga.me.uiManager.offScreenPointerPrefab, Ga.me.uiManager.pointersContainer);
                _pointerImage = _pointer.GetComponent<Image>();
            }
            if (showHealthNumbers)
            {
                _numDisplay = Instantiate(Ga.me.uiManager.numDisplayPrefab, Ga.me.uiManager.barContainer).GetComponent<TextMeshProUGUI>();
                _numDisplayTransform = _numDisplay.transform;
            }


        }
    }
    Brain _br;
    Vector3 _screenCenter;
    RectTransform _pointer;
    Image _pointerImage;
    [SerializeField] Vector3 offset = new Vector3(0, 2, 0);
    [HideInInspector] public Vector3 projectedPos;
    [HideInInspector] public Vector3 projectedPosOffset;
    [SerializeField] bool showPointerOffScreen, showHealthBar, showHealthNumbers;

    void OnEnable()
    {
        Ga.OnBrainAddRemove += CallEvOnBrainAddRemove;
    }

    void OnDisable()
    {
        Ga.OnBrainAddRemove -= CallEvOnBrainAddRemove;
    }

    void CallEvOnBrainAddRemove(Brain brain, GenChange change)
    {
        if (change == GenChange.Add || brain != Br) return;
        if (showPointerOffScreen) Destroy(_pointer.gameObject);
        if (showHealthBar)
        {
            Destroy(_healthBar.gameObject);
            Destroy(_shieldBar.gameObject);
        }
        if (showHealthNumbers) Destroy(_numDisplay.gameObject);
    }


    void LateUpdate()
    {
        projectedPos = Ga.me.camRig.cam.WorldToScreenPoint(Br.myTransform.position);
        projectedPosOffset = Ga.me.camRig.cam.WorldToScreenPoint(Br.myTransform.position + offset);
        pointerOffScreen();
        healthBar();
        healthNumbers();
        return;

        void pointerOffScreen()
        {
            if (!showPointerOffScreen) return;

            bool isBehind = Vector3.Dot(Ga.me.camRig.camTransform.forward, Br.myTransform.position - Ga.me.camRig.camTransform.position) < 0;
            if (isBehind) projectedPos = _screenCenter - (projectedPos - _screenCenter).normalized * Screen.width;
            int offsetPointer = 50;
            bool isOffScreen = projectedPos.x > Screen.width + offsetPointer || projectedPos.x + offsetPointer < 0 ||
                               projectedPos.y > Screen.height + offsetPointer || projectedPos.y + offsetPointer < 0 ||
                               isBehind;

            if (isOffScreen)
            {
                _pointerImage.enabled = true;

                projectedPos.x = Mathf.Clamp(projectedPos.x, 0, Screen.width);
                projectedPos.y = Mathf.Clamp(projectedPos.y, 0, Screen.height);

                RectTransform canvasRect = _pointer.parent as RectTransform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, projectedPos, null, out Vector2 localPos);
                _pointer.anchoredPosition = localPos;

                Vector3 angleDir = projectedPos - _screenCenter;
                if (isBehind) angleDir = _screenCenter - projectedPos;
                float angle = Mathf.Atan2(angleDir.y, angleDir.x) * Mathf.Rad2Deg;
                _pointer.localRotation = Quaternion.Euler(0, 0, angle - 90f);
            }
            else
            {
                _pointerImage.enabled = false;
            }
        }

        void healthBar()
        {
            if (!showHealthBar) return;
            _healthBarTransform.position = projectedPosOffset;
        }

        void healthNumbers()
        {
            if (!showHealthNumbers) return;
            _numDisplayTransform.position = projectedPosOffset;
        }
    }

    public void UiUpdate()
    {
        int healthCurrent = (int)Br.health.HealthCurrent;
        int shieldCurrent = (int)Br.health.ShieldCurrent;
        float shieldMax = Br.health.shieldMax;
        if (showHealthBar)
        {
            float healthMax = Br.character.GetStat(Stats.Health);
            _healthBar.color = Color.Lerp(Color.red, Color.green, healthCurrent / healthMax);
            _healthBar.fillAmount = healthCurrent / healthMax;
            if (shieldCurrent > 0) _shieldBar.fillAmount = shieldCurrent / shieldMax;
        }

        if (!showHealthNumbers) return;
        string healthDisplay = $"<color=green>{healthCurrent}/{Br.character.GetStat(Stats.Health)}</color>";
        if (shieldCurrent > 0)
        {
            _numDisplay.text = $"<color=blue>{shieldCurrent}/{(int)shieldMax}\n{healthDisplay}";
            return;
        }
        _numDisplay.text = healthDisplay;
    }

}
