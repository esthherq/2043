using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class PickAnEnding : MonoBehaviour
{
    [Header("GameObjects (deactivated by default)")]
    [Tooltip("Дочерний объект с диалогом (PickAnEndingDialogue). Должен быть выключен вначале.")]
    public GameObject pickDialogueGO;
    [Tooltip("Дочерний объект с выбором (PickAnEnding). Должен быть выключен вначале.")]
    public GameObject pickEndingGO;

    [Header("Optional")]
    [Tooltip("Если у вас есть SceneTransition в сцене — можно перетащить сюда, иначе найдём автоматически.")]
    public SceneTransition sceneTransition;

    [Header("Audio (optional)")]
    [Tooltip("Текущий аудиоисточник (музыка/фоновый звук), который нужно затухать. Можно оставить пустым.")]
    public AudioSource currentMusicSource;
    [Tooltip("Аудиоисточник, который будет проигрываться вместо текущего (будет fade-in до targetVolume).")]
    public AudioSource targetMusicSource;
    [Tooltip("Целевая громкость для targetMusicSource (0..1).")]
    [Range(0f, 1f)]
    public float targetVolume = 0.3f;
    [Tooltip("Длительность затухания currentMusicSource (в секундах).")]
    public float fadeOutDuration = 1.5f;
    [Tooltip("Длительность нарастания targetMusicSource (в секундах).")]
    public float fadeInDuration = 1.5f;
    [Tooltip("Если true — остановим currentMusicSource после того, как его громкость достигнет 0.")]
    public bool stopOldAfterFade = true;

    // Internal
    private DialogueTrigger dialogueTrigger;
    private bool dialogueStarted = false;
    private bool choiceEnabled = false;

    private Coroutine audioCrossfadeCoroutine;

    private void Awake()
    {
        if (pickDialogueGO != null)
            pickDialogueGO.SetActive(false);

        if (pickEndingGO != null)
            pickEndingGO.SetActive(false);

        // Попытка найти DIalogueTrigger заранее (в дочерях pickDialogueGO)
        if (pickDialogueGO != null)
            dialogueTrigger = pickDialogueGO.GetComponentInChildren<DialogueTrigger>();

        // Попытка найти SceneTransition, если не назначен в инспекторе
        if (sceneTransition == null)
            sceneTransition = FindObjectOfType<SceneTransition>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (dialogueStarted) return; // уже запущено

        if (other.CompareTag("Player"))
        {
            var player = other.GetComponent<PlayerController>();
            if (player == null) return;

            // Проверяем условие: ровно 6 (вы просили = 6)
            if (player.gemsAmount == 6)
            {
                // Запускаем аудиокроссфейд (если задано)
                TryStartAudioCrossfade();

                StartCoroutine(StartDialogueSequence(player));
            }
        }
    }

    private IEnumerator StartDialogueSequence(PlayerController player)
    {
        dialogueStarted = true;

        // Включаем объект с диалогом
        if (pickDialogueGO != null)
            pickDialogueGO.SetActive(true);

        // Найдём DialogueTrigger (если не нашли в Awake)
        if (dialogueTrigger == null && pickDialogueGO != null)
            dialogueTrigger = pickDialogueGO.GetComponentInChildren<DialogueTrigger>();

        // Если есть триггер — запускаем диалог
        Dialogue dialogueToWatch = null;
        if (dialogueTrigger != null)
        {
            // если нужно, можно заблокировать игрока на время диалога
            // player.FreezeMovement();

            dialogueTrigger.TriggerDialogue();

            // Попробуем получить Dialogue из dialogueTrigger (public field в вашем классе)
            FieldInfo f = typeof(DialogueTrigger).GetField("dialogue", BindingFlags.Public | BindingFlags.Instance);
            if (f != null)
            {
                dialogueToWatch = f.GetValue(dialogueTrigger) as Dialogue;
            }
            else
            {
                // Также проверим свойство
                PropertyInfo p = typeof(DialogueTrigger).GetProperty("dialogue", BindingFlags.Public | BindingFlags.Instance);
                if (p != null)
                    dialogueToWatch = p.GetValue(dialogueTrigger) as Dialogue;
            }
        }

        // Ожидаем окончания диалога — реализуем гибкий polling, основанный на Reflection,
        // а также на количестве строк в Dialogue (fallback).
        int totalLines = (dialogueToWatch != null) ? dialogueToWatch.dialogueLines.Count : 0;
        yield return StartCoroutine(WaitForDialogueToFinish(totalLines));

        // Диалог закончился — включаем выбор
        if (pickEndingGO != null)
        {
            pickEndingGO.SetActive(true);
            SetupChoiceTriggers();
            choiceEnabled = true;
        }

        // Если замораживали игрока — можно разморозить:
        // player.UnfreezeMovement();
    }

    private IEnumerator WaitForDialogueToFinish(int totalLines)
    {
        // Пытаться найти DialogueManager.Instance
        Type dmType = null;
        object dmInstance = null;

        // Поиск типа DialogueManager в сборке
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            dmType = asm.GetType("DialogueManager");
            if (dmType != null) break;
        }

        if (dmType != null)
        {
            // Попробуем получить static Instance
            var instProp = dmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            if (instProp != null)
                dmInstance = instProp.GetValue(null);
            else
            {
                var instField = dmType.GetField("Instance", BindingFlags.Public | BindingFlags.Static);
                if (instField != null)
                    dmInstance = instField.GetValue(null);
            }
        }

        float timeout = 60f; // safety timeout (на случай, если ничего не обнаружили) — 60 сек
        float elapsed = 0f;

        while (true)
        {
            // 1) Если есть DialogueManager и в нём есть булевое поле/свойство, указывающее что диалог активен — используем его
            if (dmInstance != null)
            {
                // common names
                string[] boolNames = new string[] { "isDialogueActive", "IsDialogueActive", "isPlaying", "IsPlaying", "dialogueIsActive", "dialogueActive", "isOpen" };
                foreach (var name in boolNames)
                {
                    var pb = dmType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                    if (pb != null && pb.PropertyType == typeof(bool))
                    {
                        bool val = (bool)pb.GetValue(dmInstance);
                        if (!val) yield break;
                        else goto CONTINUE_WAIT;
                    }
                    var fb = dmType.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (fb != null && fb.FieldType == typeof(bool))
                    {
                        bool val = (bool)fb.GetValue(dmInstance);
                        if (!val) yield break;
                        else goto CONTINUE_WAIT;
                    }
                }

                // 2) Если есть целочисленное поле индекса строки — сравним с totalLines
                string[] intNames = new string[] { "currentLine", "currentIndex", "currentLineIndex", "lineIndex", "dialogueIndex", "sentenceIndex" };
                foreach (var name in intNames)
                {
                    var pi = dmType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                    if (pi != null && (pi.PropertyType == typeof(int) || pi.PropertyType == typeof(long)))
                    {
                        int idx = Convert.ToInt32(pi.GetValue(dmInstance));
                        if (totalLines > 0 && idx >= totalLines) yield break;
                        else goto CONTINUE_WAIT;
                    }
                    var fi = dmType.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (fi != null && (fi.FieldType == typeof(int) || fi.FieldType == typeof(long)))
                    {
                        int idx = Convert.ToInt32(fi.GetValue(dmInstance));
                        if (totalLines > 0 && idx >= totalLines) yield break;
                        else goto CONTINUE_WAIT;
                    }
                }
            }

            // 3) Fallback: если у нас есть Dialogue (кол-во строк) — и если UI не активен или нет progress в течение некоторого времени — считаем, что закончилось.
            // Простая эвристика: если Dialogue отсутствует — ждём пока какой-то тип DialogueManager исчезнет из сцены (проверка не дала результата) — тогда выходим по таймауту.
            if (totalLines > 0)
            {
                // если нет DialogueManager, но есть dialogueTrigger — попробуем ждать пока UI Text не исчезнет.
                // Здесь простой вариант: ждем, пока не пройдет приблизительно (lines * avgTimePerLine) + margin.
                float avgPerLine = 1.1f; // среднее время на строку — небольшая эвристика
                float waitTime = totalLines * avgPerLine + 0.2f;
                yield return new WaitForSeconds(waitTime);
                yield break;
            }

        CONTINUE_WAIT:
            elapsed += Time.unscaledDeltaTime;
            if (elapsed > timeout)
            {
                Debug.LogWarning("[PickAnEnding] WaitForDialogueToFinish timed out, proceeding.");
                yield break;
            }
            yield return null;
        }
    }

    private void SetupChoiceTriggers()
    {
        if (pickEndingGO == null) return;

        // Найдём все BoxCollider2D в дочерях pickEndingGO и добавим им компонент-слушатель (вложенный класс)
        var colliders = pickEndingGO.GetComponentsInChildren<BoxCollider2D>(true);
        foreach (var col in colliders)
        {
            // Пропускаем если не trigger
            if (!col.isTrigger) continue;

            // Добавляем компонент ChoiceTrigger (вложенный класс) если его ещё нет
            ChoiceTrigger ct = col.gameObject.GetComponent<ChoiceTrigger>();
            if (ct == null)
            {
                ct = col.gameObject.AddComponent<ChoiceTrigger>();
                ct.Initialize(this);
            }
        }
    }

    // Эти методы вызываются ChoiceTrigger'ом при взаимодействии с игроком
    private void OnChoiceRestart()
    {
        if (sceneTransition == null)
            sceneTransition = FindObjectOfType<SceneTransition>();

        if (sceneTransition != null)
            sceneTransition.toEnding1();
        else
            Debug.LogWarning("[PickAnEnding] SceneTransition not found (Restart).");
    }

    private void OnChoiceBreak()
    {
        if (sceneTransition == null)
            sceneTransition = FindObjectOfType<SceneTransition>();

        if (sceneTransition != null)
            sceneTransition.toEnding2();
        else
            Debug.LogWarning("[PickAnEnding] SceneTransition not found (Break).");
    }

    // Вложенный класс-слушатель (добавляется динамически на объекты с коллайдером)
    private class ChoiceTrigger : MonoBehaviour
    {
        private PickAnEnding parent;

        public void Initialize(PickAnEnding p)
        {
            parent = p;
            // убедимся, что этот объект имеет нужную метку (типа Restart/Break)
            // тэг должен быть установлен вручную в инспекторе на объекте.
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (parent == null) return;

            // Определяем действие по тегу того объекта, на котором висит этот компонент
            string t = gameObject.tag;
            if (t == "Restart")
            {
                parent.OnChoiceRestart();
            }
            else if (t == "Break")
            {
                parent.OnChoiceBreak();
            }
            else
            {
                Debug.Log("[PickAnEnding] ChoiceTrigger hit by player but object tag is neither Restart nor Break: " + t);
            }
        }
    }

    // ---------- Audio helpers ----------

    private void TryStartAudioCrossfade()
    {
        // если нет цели для проигрывания — ничего не делаем
        if (currentMusicSource == null && targetMusicSource == null) return;

        // если целевой источник уже играет на нужной громкости — ничего не делаем
        if (targetMusicSource != null && Mathf.Approximately(targetMusicSource.volume, targetVolume))
        {
            // возможно старый источник всё ещё играет — но цель уже в нужной громкости
            return;
        }

        // прерываем предыдущий кроссфейд (если есть)
        if (audioCrossfadeCoroutine != null)
            StopCoroutine(audioCrossfadeCoroutine);

        audioCrossfadeCoroutine = StartCoroutine(CrossfadeMusicCoroutine());
    }

    private IEnumerator CrossfadeMusicCoroutine()
    {
        // Защита
        AudioSource from = currentMusicSource;
        AudioSource to = targetMusicSource;

        float startFromVol = (from != null) ? from.volume : 0f;
        float startToVol = 0f;

        if (to != null)
        {
            // если target уже играет — помним текущую громкость и сделаем fade от неё (но обычно хотим начинать с 0)
            startToVol = to.volume;
            // Установим моментальный 0 (чтобы начать нарастающее воспроизведение) только если он не равен 0
            if (!Mathf.Approximately(startToVol, 0f))
                to.volume = 0f;
            // обеспечим, что источник играет
            if (!to.isPlaying) to.Play();
        }

        float t = 0f;
        float maxDuration = Mathf.Max(fadeOutDuration, fadeInDuration, 0.0001f);

        // Используем unscaled time, чтобы fade работал независимо от Time.timeScale
        while (t < maxDuration)
        {
            t += Time.unscaledDeltaTime;
            // от 0..1
            float normOut = (fadeOutDuration > 0f) ? Mathf.Clamp01(t / fadeOutDuration) : 1f;
            float normIn = (fadeInDuration > 0f) ? Mathf.Clamp01(t / fadeInDuration) : 1f;

            if (from != null)
            {
                float newVol = Mathf.Lerp(startFromVol, 0f, normOut);
                from.volume = newVol;
            }

            if (to != null)
            {
                float newVol = Mathf.Lerp(0f, targetVolume, normIn);
                to.volume = newVol;
            }

            yield return null;
        }

        // Гарантируем конечные значения
        if (from != null)
        {
            from.volume = 0f;
            if (stopOldAfterFade) from.Stop();
        }
        if (to != null)
        {
            to.volume = targetVolume;
        }

        audioCrossfadeCoroutine = null;
    }
}