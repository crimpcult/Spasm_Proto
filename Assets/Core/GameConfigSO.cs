using UnityEngine;

// Editable in the Inspector without touching code - double-click
// Assets/Resources/GameConfig.asset to add/rename maps and their spawn
// points. GameManager loads this from Resources at startup since it never
// has a scene presence of its own to drag a reference onto.
[CreateAssetMenu(fileName = "GameConfig", menuName = "Spasm/Game Config")]
public class GameConfigSO : ScriptableObject
{
    public GameManager.MapEntry[] availableMaps = new GameManager.MapEntry[]
    {
        new GameManager.MapEntry
        {
            displayName = "Sample Scene",
            sceneName = "SampleScene",
            spawnPointNames = new string[] { "Default" }
        }
    };
}
