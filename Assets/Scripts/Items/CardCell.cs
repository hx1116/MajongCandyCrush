using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 🔥 直接定义枚举（放在类外面或里面都可以）
public enum CardAreaType
{
    Init,    // 0 初始区
    Grid14,     // 1 14格区域
    Standby   // 2 暂存区
}

public class CardCell : MonoBehaviour
{
    public int cardID;

    // 👇 把 int 改成 枚举！！！
    public CardAreaType curArea;

    public MeshRenderer meshRenderer;

    public SpriteRenderer icon1, icon2;
    public SpriteRenderer icon3;

    public void InitCell(int cardID)
    {
        this.cardID = cardID;
        // meshRenderer.material = GameManager.instance.colorConfig.colorList[colorID].material;
        icon1.sprite = GameManager.instance.cardSkinConfig.cardSkinList[cardID].surfaceSpr;
        // icon2.sprite = GameManager.instance.colorConfig.colorList[colorID].surfaceSpr;
    }
}