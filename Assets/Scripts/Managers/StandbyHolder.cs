using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public class StandbyHolder : MonoBehaviour
{
    [Header("===== 待命区设置（5格） =====")]
    public float slotSpacing = 2.2f;
    public float bottomZOffset = 4.5f;

    public List<BottomCell> standbyCellList = new List<BottomCell>();
    public bool _isAnimating = false;

    public void InitStandbyHolder()
    {
        standbyCellList.Clear();
        CreateStandbyGrids(5);
    }

    void CreateStandbyGrids(int count)
    {
        float totalWidth = (count - 1) * slotSpacing;
        for (int i = 0; i < count; i++)
        {
            BottomCell cell = GameManager.instance.poolManager.GetBottomCell();
            cell.transform.SetParent(transform);
            float xPos = (i * slotSpacing) - (totalWidth / 2);
            float yPos = 0f;
            float zPos = bottomZOffset;
            cell.transform.localPosition = new Vector3(xPos, yPos, zPos);
            cell.InitBottomCell(false);
            cell.CreateColumn();
            standbyCellList.Add(cell);
        }
    }



    // ======================================================================
    // ✅ 外部调用：把卡牌移动到 待命区
    // ======================================================================
    public void MoveCardToStandby(CardCell card)
    {
        if (card == null || _isAnimating) return;
        BottomCell emptyCell = FindFirstEmptyCell();

        if (emptyCell == null)
        {
              _isAnimating = false;
            Debug.Log("待命区已满");
            return;
        }

        _isAnimating = true;
        RemoveCardFromOrigin(card);
        FlyCardToTarget(card, emptyCell, () =>
        {
            card.curArea =CardAreaType.Standby; ; // 更新卡牌当前区域为待命区
            _isAnimating = false;
        });
    }

    BottomCell FindFirstEmptyCell()
    {
        foreach (var cell in standbyCellList)
            if (cell.hexaColumn.hexaCellList.Count == 0)
                return cell;
        return null;
    }

    void RemoveCardFromOrigin(CardCell card)
    {
        foreach (var grid in GameManager.instance.boardController.cellHolder.bottomCellList)
        {
            if (grid.hexaColumn.hexaCellList.Contains(card))
            {
                grid.hexaColumn.hexaCellList.Remove(card);
                break;
            }
        }
    }

    void RemoveCardFromStandby(CardCell card)
    {
        foreach (var grid in standbyCellList)
        {
            if (grid.hexaColumn.hexaCellList.Contains(card))
            {
                grid.hexaColumn.hexaCellList.Remove(card);
                break;
            }
        }
    }

    void FlyCardToTarget(CardCell card, BottomCell targetCell, System.Action onComplete)
    {
        Vector3 start = card.transform.position;
        Vector3 end = targetCell.transform.position;

        card.transform.SetParent(targetCell.hexaColumn.transform);

        card.transform.DOPath(
            new[] { start, (start + end) / 2 + Vector3.up * 2, end },
            0.4f,
            PathType.CatmullRom
        ).SetEase(Ease.OutQuad).OnComplete(() =>
        {
            targetCell.hexaColumn.hexaCellList.Add(card);
            targetCell.hexaColumn.UpdateColliderHeight();
            onComplete?.Invoke();
        });
    }

    public void ClearStandby()
    {
        foreach (var cell in standbyCellList)
            cell.hexaColumn.hexaCellList.Clear();
    }
}