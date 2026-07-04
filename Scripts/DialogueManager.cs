using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public GameObject dialogueBox;
    public Image characterIcon;
    public TextMeshProUGUI dialogueArea;
    public Animator animator;

    public static DialogueManager Instance;

    private Queue<DialogueLine> lines;
    private DialogueLine currentLine;
    private bool isTyping = false;
    public float typingSpeed = 0.05f;

    private DialogueTrigger currentTrigger;

    private PlayerController playerController;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        lines = new Queue<DialogueLine>();
        playerController = FindObjectOfType<PlayerController>();
    }

    public void StartDialogue(Dialogue dialogue, DialogueTrigger trigger)
    {
        currentTrigger = trigger;

        dialogueBox.SetActive(true);
        animator.Play("show");

        if (playerController != null)
            playerController.FreezeMovement();

        lines.Clear();
        foreach (var line in dialogue.dialogueLines)
            lines.Enqueue(line);

        DisplayNextDialogueLine();
    }

    public void StartDialogue(Dialogue dialogue)
    {
        StartDialogue(dialogue, null);
    }

    public void DisplayNextDialogueLine()
    {
        if (isTyping)
        {
            StopAllCoroutines();
            dialogueArea.text = currentLine.line;
            isTyping = false;
            return;
        }

        if (lines.Count == 0)
        {
            EndDialogue();
            return;
        }

        currentLine = lines.Dequeue();
        characterIcon.sprite = currentLine.character.icon;

        StopAllCoroutines();
        StartCoroutine(TypeSentence(currentLine));
    }

    private IEnumerator TypeSentence(DialogueLine dialogueLine)
    {
        isTyping = true;
        dialogueArea.text = string.Empty;

        foreach (char letter in dialogueLine.line)
        {
            dialogueArea.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
    }

    private void EndDialogue()
    {
        animator.Play("hide");
        dialogueBox.SetActive(false);

        if (playerController != null)
            playerController.UnfreezeMovement();

        if (currentTrigger != null)
        {
            GameManager.Instance.OnDialogueComplete(currentTrigger);
            currentTrigger = null;
        }
    }

    // -------------------
    // Метод для кнопки: моментально скипает весь диалог (закрывает окно и завершает диалог)
    // Привяжи этот метод к кнопке через OnClick() в инспекторе.
    public void SkipAllDialogue()
    {
        // Если окно уже скрыто — ничего не делаем
        if (dialogueBox == null || !dialogueBox.activeSelf)
            return;

        // Останавливаем печать и очищаем очередь — значит диалог завершён
        StopAllCoroutines();
        isTyping = false;

        if (lines != null)
            lines.Clear();

        // Сразу завершаем диалог, как будто пользователь досмотрел всё
        EndDialogue();
    }
}