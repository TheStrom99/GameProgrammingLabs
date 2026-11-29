using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelUnlockManager : MonoBehaviour
{
    public List<Button> levelButtons = new List<Button>();
    public List<Text> starLabels = new List<Text>();

    public void RefreshUnlockState()
    {
        int unlocked = GlobalData.SharedInstance.unlockedLevel;

        for (int i = 0; i < levelButtons.Count; i++)
        {
            int levelNum = i + 1;
            bool isOpen = levelNum <= unlocked;
            Button btn = levelButtons[i];
            if (btn != null)
                btn.interactable = isOpen;

            if (i < starLabels.Count && starLabels[i] != null)
            {
                if (!isOpen)
                {
                    starLabels[i].text = "Закрыт";
                    starLabels[i].color = new Color(0.62f, 0.66f, 0.72f);
                }
                else
                {
                    int s = GlobalData.SharedInstance.starsByLevel[levelNum];
                    starLabels[i].text = FormatStars(s);
                    starLabels[i].color = s > 0 ? new Color(1f, 0.84f, 0.22f) : new Color(0.75f, 0.82f, 0.90f);
                }
            }
        }
    }

    public static string FormatStars(int stars)
    {
        int clamped = Mathf.Clamp(stars, 0, 3);
        return new string('★', clamped) + new string('☆', 3 - clamped);
    }
}
