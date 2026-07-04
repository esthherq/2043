using UnityEngine;

public class GamePause : MonoBehaviour
{
    public GameObject canvasObj;
    private bool wasCursorLocked;
    private bool isPaused = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    private void TogglePause()
    {
        if (!isPaused)
        {
            wasCursorLocked = (Cursor.lockState == CursorLockMode.Locked);
            canvasObj.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Time.timeScale = 0f;
            AudioListener.pause = true;
            isPaused = true;
        }
        else
        {
            canvasObj.SetActive(false);
            if (wasCursorLocked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            Time.timeScale = 1f;
            AudioListener.pause = false;
            isPaused = false;
        }
    }

    public void ResumeGame()
    {
        if (isPaused)
        {
            TogglePause();
        }
    }
}