using UnityEngine;

public class GlobalData
{
    private static GlobalData instance = null;

    public static GlobalData SharedInstance
    {
        get
        {
            if (instance == null)
            {
                instance = new GlobalData();
            }
            return instance;
        }
    }

    public const int TotalCatalogLevels = 12;
    public int unlockedLevel = 2;
    public int pendingLevel = 1;
    public string pendingTarget = "Game";
    public int[] starsByLevel = new int[TotalCatalogLevels + 1];
    public float[] bestTimeByLevel = new float[TotalCatalogLevels + 1];

    private GlobalData()
    {
        // по умолчанию открыт первый уровень; результат прохождения сохраняется между экранами
        unlockedLevel = 1;
    }

    public int EvaluateStars(int level, float seconds)
    {
        float threeStarLimit = 16f + (level - 1) * 4f;
        float twoStarLimit = 26f + (level - 1) * 6f;

        if (seconds <= threeStarLimit) return 3;
        if (seconds <= twoStarLimit) return 2;
        return 1;
    }

    public void RecordVictory(int level, float seconds)
    {
        int earned = EvaluateStars(level, seconds);
        if (level >= 1 && level <= TotalCatalogLevels)
        {
            if (earned > starsByLevel[level])
                starsByLevel[level] = earned;

            if (bestTimeByLevel[level] <= 0f || seconds < bestTimeByLevel[level])
                bestTimeByLevel[level] = seconds;

            if (level >= unlockedLevel && unlockedLevel < TotalCatalogLevels)
                unlockedLevel = level + 1;
        }
    }
}
