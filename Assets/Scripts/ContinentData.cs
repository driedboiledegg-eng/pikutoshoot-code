using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(
    fileName = "NewContinent",
    menuName = "Game/ContinentData")]
public class ContinentData : ScriptableObject
{
    [Header("=== 大陸情報 ===")]
    public string continentName = "第一大陸";
    public Sprite continentMapImage;

    [Header("=== ステージリスト ===")]
    public List<StageData> stages =
        new List<StageData>();
}