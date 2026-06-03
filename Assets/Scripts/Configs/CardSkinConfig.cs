using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

[CreateAssetMenu(fileName = "ColorConfigSO", menuName = "GameData/ColorConfigSO")]
public class CardSkinConfig : ScriptableObject
{
    public List<CardSkinData> cardSkinList;
}
[Serializable]
public class CardSkinData
{
    // public int colorID;

    // public EnumHexaColorType colorType;

    // public Color colorValue;

    // public Material material;

    public Sprite surfaceSpr;
    public int cardID;  //牌的ID
    public int cardType; //牌的类型  1万 2筒 3条 4风 5花

}