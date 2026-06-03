using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 六边形列（一组堆叠的格子）
/// 功能：管理一列格子的生成、移动、合并、数据、碰撞体
/// </summary>
public class CardColumn : MonoBehaviour
{
    // 单列包含的所有六边形格子对象
    public List<CardCell> hexaCellList;

    // 颜色ID列表，与格子一一对应
    public List<int> cellColorList;

    // 最顶部格子的颜色ID（用于合并判断）
    public int topColorID;

    // 列的数据结构（分层 + 颜色 + 数量）
    public CardColumnData currentHexaColumnData;

    // 格子之间的垂直间距
    private const float localSpacingY = 0.25f;

    // 碰撞体基础高度单位
    private const float colliderHeight = 0.26f;

    // 碰撞器（用于点击拖拽检测）
    public BoxCollider boxCollider;

    // 当前列所属的底部单元格（地图位置）
    public BottomCell currentBottomCell;

    // 当前列所属的持有区（底部栏）
    public CellHolder cellHoder;

    // 在持有区中的原始位置
    public Vector3 positionInHoler;

    // 是否被玩家选中拖拽
    public bool isSelected;

    // 射线检测偏移（防止位置偏差）
    public float offsetRaycast;

    // 列状态：空闲 / 移动中
    public enum COLUMN_STATE
    {
        IDLE,
        MOVING
    };

    public COLUMN_STATE currentColumnState;

    void Start()
    {

    }

    void Update()
    {
        // 被选中时，每帧检测下方底部格子
        if (isSelected)
            GetBottomCell();
    }

    /// <summary>
    /// 初始化列（清空数据、重置状态）
    /// </summary>
    public void InitColumn()
    {
        hexaCellList = new List<CardCell>();
        cellColorList = new List<int>();
        boxCollider = GetComponent<BoxCollider>();
        isSelected = false;
        currentHexaColumnData = new CardColumnData();
        topColorID = -1;
        currentColumnState = COLUMN_STATE.IDLE;
        currentBottomCell = null;
    }

    /// <summary>
    /// 根据数据创建一列六边形
    /// </summary>
    public void CreateColumn(CardColumnData hexaColumnData)
    {
        currentHexaColumnData = hexaColumnData;

        for (int i = 0; i < hexaColumnData.columnDataList.Count; i++)
        {
            for (int j = 0; j < hexaColumnData.columnDataList[i].columnValue; j++)
            {
                CardCell cell = GameManager.instance.poolManager.GetHexaCell();
                cell.transform.SetParent(transform);
                cell.transform.localPosition = new Vector3(0, localSpacingY * (1 + hexaCellList.Count), 0);
                cell.InitCell(hexaColumnData.columnDataList[i].colorID);
                cellColorList.Add(hexaColumnData.columnDataList[i].colorID);
                hexaCellList.Add(cell);
            }
        }

        if (currentHexaColumnData.columnDataList.Count > 0)
        {
            if (currentHexaColumnData.columnDataList[currentHexaColumnData.columnDataList.Count - 1].columnValue > 0)
                topColorID = currentHexaColumnData.columnDataList[currentHexaColumnData.columnDataList.Count - 1].colorID;
            else
                topColorID = -1;
        }
        else
            topColorID = -1;

        UpdateColliderHeight();
    }

    /// <summary>
    /// 移除顶层的一组格子（被合并时调用）
    /// </summary>
    public void Push()
    {
        int dataCount = currentHexaColumnData.columnDataList.Count;
        int topSize = currentHexaColumnData.columnDataList[dataCount - 1].columnValue;

        for (int i = 0; i < topSize; i++)
        {
            cellColorList.RemoveAt(cellColorList.Count - 1);
            hexaCellList.RemoveAt(hexaCellList.Count - 1);
        }

        currentHexaColumnData.columnDataList.RemoveAt(currentHexaColumnData.columnDataList.Count - 1);

        if (hexaCellList.Count > 0)
        {
            topColorID = currentHexaColumnData.columnDataList[currentHexaColumnData.columnDataList.Count - 1].colorID;
        }
        else
        {
            topColorID = -1;
            GameManager.instance.boardController.cardColumnsInMap.Remove(this);
        }
    }

    /// <summary>
    /// 接收另一列的顶层格子（合并时调用）
    /// </summary>
    public void Pop(CardColumn addColumn)
    {
        int dataCount = currentHexaColumnData.columnDataList.Count;
        int topSize = currentHexaColumnData.columnDataList[dataCount - 1].columnValue;

        int addDataCount = addColumn.currentHexaColumnData.columnDataList.Count;
        int addTopSize = addColumn.currentHexaColumnData.columnDataList[addDataCount - 1].columnValue;
        int addTopColor = addColumn.currentHexaColumnData.columnDataList[addDataCount - 1].colorID;

        for (int i = 0; i < addTopSize; i++)
        {
            cellColorList.Add(addTopColor);
            hexaCellList.Add(addColumn.hexaCellList[addColumn.hexaCellList.Count - 1 - i]);
        }

        currentHexaColumnData.columnDataList[dataCount - 1].columnValue += addTopSize;
    }

    /// <summary>
    /// 将持有区的列放置到地图上
    /// </summary>
    public void AddCellColumn(CardColumn addCellColumn)
    {
        currentHexaColumnData.columnDataList = new List<ColumnData>();

        for (int i = 0; i < addCellColumn.currentHexaColumnData.columnDataList.Count; i++)
        {
            currentHexaColumnData.columnDataList.Add(addCellColumn.currentHexaColumnData.columnDataList[i]);
        }

        for (int i = 0; i < addCellColumn.hexaCellList.Count; i++)
        {
            CardCell cell = addCellColumn.hexaCellList[i];
            cell.transform.SetParent(transform);
            cell.transform.localPosition = new Vector3(0, localSpacingY * (1 + hexaCellList.Count), 0);
            hexaCellList.Add(cell);
        }

        UpdateColliderHeight();
        UpdateColorList();
    }

    /// <summary>
    /// 移动道具：将列移动到新位置
    /// </summary>
    public void AddMovingCells(CardColumn addCellColumn)
    {
        currentHexaColumnData.columnDataList = new List<ColumnData>();

        for (int i = 0; i < addCellColumn.currentHexaColumnData.columnDataList.Count; i++)
        {
            currentHexaColumnData.columnDataList.Add(addCellColumn.currentHexaColumnData.columnDataList[i]);
        }

        for (int i = 0; i < addCellColumn.hexaCellList.Count; i++)
        {
            CardCell cell = addCellColumn.hexaCellList[i];
            cell.transform.SetParent(transform);
            cell.transform.localPosition = new Vector3(0, localSpacingY * (1 + hexaCellList.Count), 0);
            hexaCellList.Add(cell);
        }

        UpdateColliderHeight();
        UpdateColorList();
    }

    /// <summary>
    /// 直接添加指定数量的新格子
    /// </summary>
    public void AddNewHexaCell(int numberCell)
    {
        for (int i = 0; i < numberCell; i++)
        {
            CardCell cell = GameManager.instance.poolManager.GetHexaCell();
            cell.transform.SetParent(transform);
            cell.transform.localPosition = new Vector3(0, localSpacingY * (1 + hexaCellList.Count), 0);
            hexaCellList.Add(cell);
        }

        UpdateColliderHeight();
    }

    /// <summary>
    /// 根据格子数量自动更新碰撞体尺寸与中心
    /// </summary>
    public void UpdateColliderHeight()
    {
        if (boxCollider != null)
        {
            boxCollider.size = new Vector3(2.25f, colliderHeight * hexaCellList.Count, 2.25f);
            boxCollider.center = new Vector3(0, colliderHeight * hexaCellList.Count * 0.5f, 0);
        }
    }

    /// <summary>
    /// 拖拽时扩大碰撞体，防止丢失检测
    /// </summary>
    public void ExtendColliderHeight()
    {
        if (boxCollider != null)
        {
            boxCollider.size = new Vector3(1, colliderHeight * hexaCellList.Count + 2.0f, 1);
        }
    }

    /// <summary>
    /// 刷新颜色列表与顶部颜色ID
    /// </summary>
    public void UpdateColorList()
    {
        for (int i = 0; i < currentHexaColumnData.columnDataList.Count; i++)
        {
            for (int j = 0; j < currentHexaColumnData.columnDataList[i].columnValue; j++)
            {
                cellColorList.Add(currentHexaColumnData.columnDataList[i].colorID);
            }
        }

        topColorID = currentHexaColumnData.columnDataList[currentHexaColumnData.columnDataList.Count - 1].colorID;
    }

    /// <summary>
    /// 取消拖拽，回到持有区原始位置
    /// </summary>
    public void MoveBack()
    {
        currentColumnState = COLUMN_STATE.MOVING;
        if (cellHoder != null)
        {
            transform.SetParent(cellHoder.transform);
            transform.DOLocalMove(positionInHoler, 0.2f).SetEase(Ease.Linear).SetDelay(0.0f).OnComplete(() =>
            {
                currentColumnState = COLUMN_STATE.IDLE;
            });
        }

    }

    /// <summary>
    /// 移动道具取消时，回到原来的底部格子
    /// </summary>
    public void MoveToLastBottom()
    {
        currentColumnState = COLUMN_STATE.MOVING;
        transform.SetParent(currentBottomCell.transform);
        transform.DOLocalMove(Vector3.zero, 0.2f).SetEase(Ease.Linear).SetDelay(0.0f).OnComplete(() =>
        {
            currentColumnState = COLUMN_STATE.IDLE;
        });
    }

    /// <summary>
    /// 移动到指定目标位置
    /// </summary>
    public void MoveToTarget(Vector3 targetPos)
    {
        currentColumnState = COLUMN_STATE.MOVING;
        Debug.Log("START MOVE");

        transform.DOLocalMove(targetPos, 0.1f).SetEase(Ease.Linear).OnComplete(() =>
        {
            Debug.Log("FINISH MOVE");
            currentColumnState = COLUMN_STATE.IDLE;
        });
    }

    /// <summary>
    /// 清空列中所有格子，回收到对象池
    /// </summary>
    public void ClearAllElements()
    {
        if (hexaCellList.Count <= 0)
            return;

        for (int i = 0; i < hexaCellList.Count; i++)
        {
            GameManager.instance.poolManager.RemoveHexaCell(hexaCellList[i]);
        }

        EmptyColumnData();
    }

    /// <summary>
    /// 清空列数据（列表、颜色、ID）
    /// </summary>
    public void EmptyColumnData()
    {
        hexaCellList.Clear();
        currentHexaColumnData.columnDataList.Clear();
        cellColorList.Clear();
        topColorID = -1;
        UpdateColliderHeight();
    }

    // 底部格子层级掩码
    public LayerMask bottomCellMaksk;

    private RaycastHit hit;
    private BottomCell hitBottomCell;

    /// <summary>
    /// 拖拽时检测下方的底部格子（用于放置与高亮）
    /// </summary>
    public void GetBottomCell()
    {
        if (Physics.Raycast(transform.position + new Vector3(0.0f, 0.0f, offsetRaycast), -transform.up, out hit, 10.0f, bottomCellMaksk))
        {
            if (hit.transform.tag == "BottomCell")
            {
                if (GameManager.instance.boardController.currentHitBottomCell == null)
                {
                    hitBottomCell = hit.transform.GetComponent<BottomCell>();

                    if (hitBottomCell.isLock)
                        return;

                    if (hitBottomCell.hexaColumn.hexaCellList.Count > 0)
                        return;

                    GameManager.instance.boardController.currentHitBottomCell = hitBottomCell;
                    hitBottomCell.SelectCell();
                }
                else
                {
                    if (hit.transform.gameObject != GameManager.instance.boardController.currentHitBottomCell.gameObject)
                    {
                        hitBottomCell = hit.transform.GetComponent<BottomCell>();

                        if (hitBottomCell.isLock)
                            return;

                        if (hitBottomCell.hexaColumn.hexaCellList.Count > 0)
                            return;

                        GameManager.instance.boardController.currentHitBottomCell.UnSelectCell();
                        GameManager.instance.boardController.currentHitBottomCell = hitBottomCell;
                        hitBottomCell.SelectCell();
                    }
                }
            }
            else
            {
                if (GameManager.instance.boardController.currentHitBottomCell != null)
                {
                    GameManager.instance.boardController.currentHitBottomCell.UnSelectCell();
                    GameManager.instance.boardController.currentHitBottomCell = null;
                }
            }
        }
        else
        {
            if (GameManager.instance.boardController.currentHitBottomCell != null)
            {
                GameManager.instance.boardController.currentHitBottomCell.UnSelectCell();
                GameManager.instance.boardController.currentHitBottomCell = null;
            }
        }
    }
}