using UnityEngine;
using UnityEngine.UI;
using System;

public class QTEManager : MonoBehaviour
{
    [Header("QTE Settings")]
    [SerializeField] private QTEData[] qteTemplates;
    [SerializeField] private Canvas qteCanvas;
    [SerializeField] private Slider timerSlider;

    private QTEData currentQTE;
    private bool[] pressed;
    private float timeLeft;
    private bool isActive;

    private PlayerController playerController;
    private GameObject currentZombieRoot;

    // Новые поля:
    private Action<bool> onCompleteCallback;
    private bool destroyOnSuccessFlag = true;

    // дефолтный цвет для кнопок (можно настроить)
    [SerializeField] private Color defaultButtonColor = Color.white;
    [SerializeField] private Color pressedButtonColor = Color.black;

    // Флаг, означающий, что QTE отменено потому что объект-зомби исчез
    private bool cancelledByZombieDestroyed = false;

    public static QTEManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (qteCanvas != null)
            qteCanvas.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!isActive) return;

        // Если объект, из-за которого стартовало QTE, исчез — отменяем QTE без урона
        if (currentZombieRoot == null)
        {
            CancelQTE();
            return;
        }

        timeLeft -= Time.deltaTime;
        timerSlider.value = timeLeft;

        for (int i = 0; i < currentQTE.keys.Length; i++)
        {
            if (!pressed[i] && Input.GetKeyDown(currentQTE.keys[i]))
            {
                pressed[i] = true;

                // имя кнопки, которое ищем в текущем шаблоне
                string keyName = currentQTE.keys[i].ToString();

                // ищем объект-кнопку исключительно внутри текущего templateUI
                if (currentQTE.templateUI != null)
                {
                    var buttonTransform = currentQTE.templateUI.transform.Find(keyName);
                    if (buttonTransform != null)
                    {
                        // берём первый Image в дочерних (как ты описал: внутри объекта кнопки есть Text и Image)
                        var img = buttonTransform.GetComponentInChildren<Image>();
                        if (img != null)
                        {
                            img.color = pressedButtonColor;
                        }
                    }
                }
            }
        }

        bool allDone = true;
        for (int i = 0; i < pressed.Length; i++)
            if (!pressed[i]) { allDone = false; break; }

        if (allDone)
        {
            EndQTE(success: true);
            return;
        }

        if (timeLeft <= 0f)
        {
            EndQTE(success: false);
        }
    }

    public void StartQTE(Transform zombieTransform, PlayerController player, bool destroyOnSuccess = true, Action<bool> onComplete = null)
    {
        if (isActive) return;
        if (player.IsInvulnerable) return;

        currentZombieRoot = zombieTransform.gameObject;
        playerController = player;

        currentQTE = qteTemplates[UnityEngine.Random.Range(0, qteTemplates.Length)];

        if (qteCanvas != null)
            qteCanvas.gameObject.SetActive(true);

        foreach (var t in qteTemplates)
            if (t.templateUI != null)
                t.templateUI.SetActive(false);

        // включаем текущий шаблон и сразу сбрасываем цвета всех кнопок в дефолт
        if (currentQTE.templateUI != null)
        {
            currentQTE.templateUI.SetActive(true);
            ResetTemplateButtonColors(currentQTE.templateUI);
        }

        timeLeft = currentQTE.duration;
        if (timerSlider != null)
        {
            timerSlider.maxValue = timeLeft;
            timerSlider.value = timeLeft;
        }

        pressed = new bool[currentQTE.keys.Length];

        playerController.FreezeMovement();
        isActive = true;

        // сохраняем параметры
        destroyOnSuccessFlag = destroyOnSuccess;
        onCompleteCallback = onComplete;

        // защита: сброс флага отмены
        cancelledByZombieDestroyed = false;
    }

    private void EndQTE(bool success)
    {
        // делаем защиту от многократных вызовов
        if (!isActive) return;
        isActive = false;

        if (qteCanvas != null)
            qteCanvas.gameObject.SetActive(false);

        if (playerController != null)
            playerController.UnfreezeMovement();

        // Вызовем колбэк прежде, чем производить действия с игроком/зомби
        onCompleteCallback?.Invoke(success);
        onCompleteCallback = null;

        if (success)
        {
            if (destroyOnSuccessFlag && currentZombieRoot != null)
                Destroy(currentZombieRoot);
        }
        else
        {
            // Если QTE отменено из-за удаления зомби — не наносим урон.
            if (!cancelledByZombieDestroyed)
            {
                if (playerController != null)
                    playerController.TakeDamage();
            }
        }

        // Сбрасываем флаги на дефолт (на всякий)
        destroyOnSuccessFlag = true;
        cancelledByZombieDestroyed = false;
        currentZombieRoot = null;
        playerController = null;
    }

    // Отмена QTE без урона (когда объект, от которого стартовали, исчез)
    private void CancelQTE()
    {
        // помечаем причину отмены и завершаем как "неуспех, но без урона"
        cancelledByZombieDestroyed = true;
        EndQTE(success: false);
    }

    // Сбрасывает цвет всех Image внутри объектов-кнопок выбранного templateUI
    private void ResetTemplateButtonColors(GameObject templateUI)
    {
        if (templateUI == null) return;

        foreach (Transform buttonTransform in templateUI.transform)
        {
            // если внутри кнопки нужный Image компонент
            var img = buttonTransform.GetComponentInChildren<Image>();
            if (img != null)
                img.color = defaultButtonColor;
        }
    }

    public bool IsActive => isActive;
}