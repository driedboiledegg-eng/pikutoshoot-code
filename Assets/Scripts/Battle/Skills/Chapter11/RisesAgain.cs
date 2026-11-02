using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （Chapter11Field.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
// 起き上がる敵（英霊）に付ける
public class RisesAgain : MonoBehaviour
{
    public GameObject prefab;
    public float riseAfter = 3f;
    public Sprite soulSprite;
    public bool evenIfSummoned = false;
    [HideInInspector] public bool used;
}
