using UnityEngine;
using System.Collections.Generic;

public static class GameSession
{
  public static int LastLevel { get; private set; } = -1;
  private static HashSet<int> CompletedLevels = new HashSet<int>();

  public static void SetLastLevel(int newLevel)
  {
    if (newLevel < 0)
    {
      Debug.LogWarning($"Invalid level: {newLevel}");
      return;
    }
    LastLevel = newLevel;
  }
  
  public static void LevelCompleted(int lvlNumber)
  {
    CompletedLevels.Add(lvlNumber);
  }

  public static bool IsLevelCompleted(int lvlNumber)
  {
    return CompletedLevels.Contains(lvlNumber);
  }

}
