using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public SceneTransition sceneTransition;
    public GameObject[] buttonObjects;

    private Dictionary<GameObject, Color> originalColors = new Dictionary<GameObject, Color>();
    private Color hoverColor = new Color(37f/255f, 150f/255f, 190f/255f);

    private void Awake()
    {
        foreach (GameObject obj in buttonObjects)
        {
            var graphic = obj.GetComponent<Graphic>();
            if (graphic != null)
            {
                originalColors[obj] = graphic.color;
            }
            else
            {
                var renderer = obj.GetComponent<Renderer>();
                if (renderer != null)
                {
                    originalColors[obj] = renderer.material.color;
                }
                else
                {
                    continue;
                }
            }

            AddEventTriggersToObject(obj);
        }
    }

    private void AddEventTriggersToObject(GameObject obj)
    {
        var trigger = obj.GetComponent<EventTrigger>() ?? obj.AddComponent<EventTrigger>();
        trigger.triggers = trigger.triggers ?? new List<EventTrigger.Entry>();

        EventTrigger.Entry entryEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entryEnter.callback.AddListener((data) => { OnHoverEnter(obj); });
        trigger.triggers.Add(entryEnter);

        EventTrigger.Entry entryExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        entryExit.callback.AddListener((data) => { OnHoverExit(obj); });
        trigger.triggers.Add(entryExit);
    }

    private void OnHoverEnter(GameObject obj)
    {
        var graphic = obj.GetComponent<Graphic>();
        if (graphic != null)
        {
            graphic.color = hoverColor;
        }
        else
        {
            var renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = hoverColor;
            }
        }
    }

    private void OnHoverExit(GameObject obj)
    {
        if (!originalColors.ContainsKey(obj)) return;

        var original = originalColors[obj];
        var graphic = obj.GetComponent<Graphic>();
        if (graphic != null)
        {
            graphic.color = original;
        }
        else
        {
            var renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = original;
            }
        }
    }

    public void PlayGame()
    {
        sceneTransition.StartFadeOut("Game");
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}