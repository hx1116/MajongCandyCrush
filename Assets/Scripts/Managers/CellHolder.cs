using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using DG.Tweening.Core.Easing;
using UnityEngine;
/**
这是六边形消除 / 合成类游戏的核心组件之一，
作用是管理玩家持有的待放置六边形列（手牌），
类似三消游戏底部的 “待消除方块栏”，负责生成、显示、刷新、回收手牌。
*/
public class CellHolder : MonoBehaviour
{
    public List<CardColumn> hexaColumnList; // 持有区里的所有列

    public CardColumn hexaColumn; // 当前选中的列

    public int currentSlots; // 当前可用手牌数量
    public List<BottomCell> bottomCellList; // 所有底部格子列表

    [Header("===== 底部手牌区设置 =====")]
    public float slotSpacing = 2.2f;   // 格子间距
    public float bottomYOffset = -4.5f; // 距离屏幕底部高度（自己可调）
                                        // 动画执行锁，防止连续点击乱序
    public bool _isAnimating = false;
    public enum DIFFICULT_LEVEL
    {
        EASY,   // 简单
        MEDIUM, // 中等
        HARD    // 困难
    };

    public DIFFICULT_LEVEL currentDifficult; // 当前难度

    private float probabilityValue; // 难度概率值

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
    public void initHandGrid()
    {
        bottomCellList = new List<BottomCell>();

        int totalSlots = 14;
        int slotsPerRow = 7;
        float rowSpacing = slotSpacing * 0.5f;

        float rowWidth = (slotsPerRow - 1) * slotSpacing;

        for (int i = 0; i < totalSlots; i++)
        {
            BottomCell bottomCell = GameManager.instance.poolManager.GetBottomCell();
            bottomCell.transform.SetParent(transform);

            int row = i / slotsPerRow;
            int col = i % slotsPerRow;

            float xPos = (col * slotSpacing) - (rowWidth / 2);
            float yPos = rowSpacing;
            float zPos = (i >= slotsPerRow) ? -2.4f : 0;

            bottomCell.transform.localPosition = new Vector3(xPos, yPos, zPos);

            bottomCell.InitBottomCell(false);
            bottomCell.CreateColumn();
            bottomCellList.Add(bottomCell);
        }
    }


    // 初始化持有区
    public void InitHolder()
    {
        currentSlots = 3;
        hexaColumnList = new List<CardColumn>();
        // CreateFirstPiece(); // 生成初始3个手牌 - 根据用户请求注释掉
        this.initHandGrid();


        // // 根据关卡配置设置难度
        // if (GameManager.instance.boardGenerator.levelConfig.Difficulty == EnumConfigDiffTypeOfMap.Easy)
        //     currentDifficult = DIFFICULT_LEVEL.EASY;
        // else if (GameManager.instance.boardGenerator.levelConfig.Difficulty == EnumConfigDiffTypeOfMap.Medium)
        //     currentDifficult = DIFFICULT_LEVEL.MEDIUM;
        // else if (GameManager.instance.boardGenerator.levelConfig.Difficulty == EnumConfigDiffTypeOfMap.Hard)
        //     currentDifficult = DIFFICULT_LEVEL.HARD;

        // 根据难度设置概率
        // switch (currentDifficult)
        // {
        //     case DIFFICULT_LEVEL.EASY:
        //         probabilityValue = 0.75f;
        //         break;
        //     case DIFFICULT_LEVEL.MEDIUM:
        //         probabilityValue = 0.5f;
        //         break;
        //     case DIFFICULT_LEVEL.HARD:
        //         probabilityValue = 0.25f;
        //         break;
        //     default:
        probabilityValue = 0.25f;
        //         break;
        // }

        // Debug.Log("PROB VALUE " + probabilityValue);
    }
    public void AddCardToEmptyGrid(CardCell newCell)
    {
        if (newCell == null) return;
        if (_isAnimating) return;

        // ============================================
        // ✅ 1. 统计当前已有卡牌数量（防越界）
        // ============================================
        int currentCardCount = 0;
        foreach (var grid in bottomCellList)
        {
            if (grid.hexaColumn.hexaCellList.Count > 0)
                currentCardCount++;
        }

        // ============================================
        // ✅ 2. 14 格已满，直接拒绝
        // ============================================
        if (currentCardCount >= bottomCellList.Count)
        {
            Debug.LogWarning("手牌区已满，无法放入新卡");
            _isAnimating = false;

            // ✅ 可选：让卡牌弹回原处
            if (GameManager.instance?.boardController != null)
            {
                // GameManager.instance.boardController.ReleaseFocusCell();
            }
            return;
        }

        _isAnimating = true;

        // ============================================
        // ✅ 3. 收集当前卡牌
        // ============================================
        List<CardCell> currentCards = new List<CardCell>();
        foreach (var grid in bottomCellList)
        {
            if (grid.hexaColumn.hexaCellList.Count > 0)
                currentCards.Add(grid.hexaColumn.hexaCellList[0]);
        }

        // ============================================
        // ✅ 4. 计算新牌插入位置（降序）
        // ============================================
        int insertIndex = 0;
        foreach (var card in currentCards)
        {
            if (card.cardID > newCell.cardID)
                insertIndex++;
            else
                break;
        }

        // ============================================
        // ✅ 5. 清空所有格子
        // ============================================
        foreach (var grid in bottomCellList)
            grid.hexaColumn.hexaCellList.Clear();

        // ============================================
        // ✅ 6. 构建最终布局
        // ============================================
        List<CardCell> finalLayout = new List<CardCell>(currentCards);
        finalLayout.Insert(insertIndex, newCell);

        // ============================================
        // ✅ 7. 双重保险（调试阶段）
        // ============================================
        if (finalLayout.Count > bottomCellList.Count)
        {
            Debug.LogError("逻辑错误：卡牌数量超过格子上限");
            _isAnimating = false;
            return;
        }

        // ============================================
        // ✅ 8. 执行移位动画（旧卡）
        // ============================================
        int completedMoves = 0;
        int totalMoves = finalLayout.Count - 1;

        for (int i = 0; i < finalLayout.Count; i++)
        {
            CardCell cell = finalLayout[i];
            BottomCell targetGrid = bottomCellList[i];

            if (cell == newCell) continue;

            cell.transform.SetParent(targetGrid.hexaColumn.transform);

            cell.transform.DOLocalMove(Vector3.zero, 0.25f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    targetGrid.hexaColumn.hexaCellList.Add(cell);
                    completedMoves++;

                    if (completedMoves >= totalMoves)
                    {
                        FlyNewCardToInsertIndex(newCell, insertIndex);
                    }
                });
        }

        // ============================================
        // ✅ 9. 原本是空的，直接飞
        // ============================================
        if (totalMoves == 0)
        {
            FlyNewCardToInsertIndex(newCell, insertIndex);
        }
    }
    private void FlyNewCardToInsertIndex(CardCell newCell, int index)
    {
        if (index >= bottomCellList.Count)
        {
            _isAnimating = false;
            return;
        }

        BottomCell targetGrid = bottomCellList[index];
        Vector3 start = newCell.transform.position;
        Vector3 end = targetGrid.transform.position;

        newCell.transform.SetParent(targetGrid.hexaColumn.transform);
        newCell.curArea = CardAreaType.Grid14; ; // 更新卡牌当前区域为14格
        newCell.transform.DOPath(
            new[] { start, (start + end) / 2 + Vector3.up * 2, end },
            0.4f,
            PathType.CatmullRom
        )
        .SetEase(Ease.OutQuad)
        .OnComplete(() =>
        {
            targetGrid.hexaColumn.hexaCellList.Add(newCell);
            targetGrid.hexaColumn.UpdateColliderHeight();
            _isAnimating = false;
        });
    }

    /// <summary>
    /// 已有卡牌排序+移位，空出指定格子，完成后执行回调
    /// </summary>
    private void SortAndShiftCells(BottomCell keepEmptyGrid, System.Action onShiftComplete)
    {
        // 收集所有当前有卡牌的格子 + 卡牌
        List<(BottomCell grid, CardCell cell)> cellPairs = new List<(BottomCell, CardCell)>();
        foreach (var grid in bottomCellList)
        {
            if (grid.hexaColumn.hexaCellList.Count > 0)
            {
                cellPairs.Add((grid, grid.hexaColumn.hexaCellList[0]));
            }
        }

        // 按 cardID 降序排序（大ID靠左）
        var sortedCells = cellPairs.OrderByDescending(p => p.cell.cardID).ToList();

        // 清空原有数据
        foreach (var pair in cellPairs)
        {
            pair.grid.hexaColumn.hexaCellList.Clear();
        }

        int animCompleteCount = 0;
        int totalAnimCount = sortedCells.Count;

        // 遍历排序后的卡牌，依次放入格子（跳过目标空位）
        int gridIndex = 0;
        foreach (var pair in sortedCells)
        {
            // 遇到需要保留的空位，跳过当前格子
            if (bottomCellList[gridIndex] == keepEmptyGrid)
            {
                gridIndex++;
            }

            BottomCell targetGrid = bottomCellList[gridIndex];
            CardCell targetCell = pair.cell;

            // 切换父物体 + 位移动画
            targetCell.transform.SetParent(targetGrid.hexaColumn.transform);
            targetCell.transform.DOLocalMove(Vector3.zero, 0.25f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    animCompleteCount++;
                    // 所有移位动画结束，执行回调
                    if (animCompleteCount >= totalAnimCount)
                    {
                        onShiftComplete?.Invoke();
                    }
                });

            targetGrid.hexaColumn.hexaCellList.Add(targetCell);
            gridIndex++;
        }

        // 边界处理：当前区域原本就没有卡牌，直接执行回调
        if (totalAnimCount == 0)
        {
            onShiftComplete?.Invoke();
        }
    }




    // 生成初始的3个手牌
    private void CreateFirstPiece()
    {
        for (int i = 0; i < currentSlots; i++)
        {
            CardColumnData firstPiece = new CardColumnData();
            firstPiece.columnDataList = new List<ColumnData>();

            // 随机生成两组颜色和数量
            ColumnData randomData1 = new ColumnData(Random.Range(1, 9), Random.Range(2, 4));
            ColumnData randomData2 = new ColumnData(Random.Range(1, 9), Random.Range(2, 5));

            firstPiece.columnDataList.Add(randomData1);
            firstPiece.columnDataList.Add(randomData2);

            // 合并相邻同色数据
            CardColumnData mergePiece = new CardColumnData();
            mergePiece.columnDataList = new List<ColumnData>();

            for (int m = 0; m < firstPiece.columnDataList.Count; m++)
            {
                if (m == 0)
                {
                    mergePiece.columnDataList.Add(new ColumnData(firstPiece.columnDataList[0].colorID, firstPiece.columnDataList[0].columnValue));
                }
                else
                {
                    if (firstPiece.columnDataList[m].colorID == mergePiece.columnDataList[mergePiece.columnDataList.Count - 1].colorID)
                    {
                        mergePiece.columnDataList[mergePiece.columnDataList.Count - 1].columnValue += firstPiece.columnDataList[m].columnValue;
                    }
                    else
                    {
                        mergePiece.columnDataList.Add(new ColumnData(firstPiece.columnDataList[m].colorID, firstPiece.columnDataList[m].columnValue));
                    }
                }
            }

            // 从对象池获取列并初始化
            CardColumn column = GameManager.instance.poolManager.GetHexaColumn();
            column.InitColumn();
            column.transform.SetParent(transform);
            column.transform.localPosition = new Vector3((i - 1) * 3.0f, 0, 0);
            column.cellHoder = this;
            column.positionInHoler = column.transform.localPosition;
            column.CreateColumn(mergePiece);
            column.cellHoder = this;
            hexaColumnList.Add(column);
            column.gameObject.SetActive(false);
            StartCoroutine(ColumnAppear(column.gameObject, i));
        }
    }

    // 手牌出现动画
    private IEnumerator ColumnAppear(GameObject column, int queueDelay)
    {
        yield return new WaitForSeconds(queueDelay * 0.15f);
        AudioManager.instance.columnSpawnSfx.Play();
        column.gameObject.SetActive(true);
        column.transform.localScale = 0.5f * Vector3.one;
        column.transform.DOScale(Vector3.one, 0.15f).SetEase(Ease.Linear);
    }

    // 生成下一组3个新手牌
    private void CreateNextPiece()
    {

        for (int i = 0; i < currentSlots; i++)
        {
            CardColumnData firstPiece = new CardColumnData();
            firstPiece.columnDataList = new List<ColumnData>();

            // 根据场上的列生成相似的新手牌（降低难度）
            if (GameManager.instance.boardController.cardColumnsInMap.Count > i)
            {
                if (GameManager.instance.boardController.cardColumnsInMap.Count <= 3)
                {
                    for (int j = 0; j < GameManager.instance.boardController.cardColumnsInMap[i].currentHexaColumnData.columnDataList.Count; j++)
                    {
                        int clampValue = GameManager.instance.boardController.cardColumnsInMap[i].currentHexaColumnData.columnDataList[j].columnValue;

                        float randomValue1 = Random.Range(0, 1.0f);
                        if (randomValue1 <= probabilityValue)
                        {
                            clampValue = GameManager.instance.boardController.cardColumnsInMap[i].currentHexaColumnData.columnDataList[j].columnValue;
                        }
                        else
                        {
                            clampValue = Random.Range(1, 7);
                        }

                        clampValue = Mathf.Clamp(clampValue, 2, 4);

                        int colorID = GameManager.instance.boardController.cardColumnsInMap[i].currentHexaColumnData.columnDataList[j].colorID;
                        float randomValue2 = Random.Range(0, 1.0f);
                        if (randomValue2 <= probabilityValue)
                        {
                            colorID = GameManager.instance.boardController.cardColumnsInMap[i].currentHexaColumnData.columnDataList[j].colorID;
                        }
                        else
                        {
                            colorID = Random.Range(1, 9);
                        }

                        ColumnData columnData = new ColumnData(colorID, clampValue);
                        firstPiece.columnDataList.Add(columnData);


                    }

                }
                else
                {
                    int randomIndex = Random.Range(0, GameManager.instance.boardController.cardColumnsInMap.Count);
                    for (int j = 0; j < GameManager.instance.boardController.cardColumnsInMap[randomIndex].currentHexaColumnData.columnDataList.Count; j++)
                    {
                        int clampValue = GameManager.instance.boardController.cardColumnsInMap[randomIndex].currentHexaColumnData.columnDataList[j].columnValue;

                        float randomValue1 = Random.Range(0, 1.0f);
                        if (randomValue1 <= probabilityValue)
                        {
                            clampValue = GameManager.instance.boardController.cardColumnsInMap[randomIndex].currentHexaColumnData.columnDataList[j].columnValue;
                        }
                        else
                        {
                            clampValue = Random.Range(1, 7);
                        }

                        clampValue = Mathf.Clamp(clampValue, 2, 4);

                        int colorID = GameManager.instance.boardController.cardColumnsInMap[randomIndex].currentHexaColumnData.columnDataList[j].colorID;
                        float randomValue2 = Random.Range(0, 1.0f);
                        if (randomValue2 <= probabilityValue)
                        {
                            colorID = GameManager.instance.boardController.cardColumnsInMap[randomIndex].currentHexaColumnData.columnDataList[j].colorID;
                        }
                        else
                        {
                            colorID = Random.Range(1, 9);
                        }

                        ColumnData columnData = new ColumnData(colorID, clampValue);
                        firstPiece.columnDataList.Add(columnData);

                    }
                }

            }
            else
            {
                // 场上无数据时随机生成
                ColumnData randomData1 = new ColumnData(Random.Range(1, 9), Random.Range(2, 4));
                ColumnData randomData2 = new ColumnData(Random.Range(1, 9), Random.Range(2, 5));

                if (randomData1.colorID == randomData2.colorID)
                {
                    ColumnData randomData3 = new ColumnData(randomData1.colorID, randomData1.columnValue + randomData2.colorID);
                    firstPiece.columnDataList.Add(randomData3);
                }
                else
                {
                    firstPiece.columnDataList.Add(randomData1);
                    firstPiece.columnDataList.Add(randomData2);
                }
            }

            // 合并相邻同色
            CardColumnData mergePiece = new CardColumnData();
            mergePiece.columnDataList = new List<ColumnData>();

            for (int m = 0; m < firstPiece.columnDataList.Count; m++)
            {
                if (m == 0)
                {
                    mergePiece.columnDataList.Add(new ColumnData(firstPiece.columnDataList[0].colorID, firstPiece.columnDataList[0].columnValue));
                }
                else
                {
                    if (firstPiece.columnDataList[m].colorID == mergePiece.columnDataList[mergePiece.columnDataList.Count - 1].colorID)
                    {
                        mergePiece.columnDataList[mergePiece.columnDataList.Count - 1].columnValue += firstPiece.columnDataList[m].columnValue;
                    }
                    else
                    {
                        mergePiece.columnDataList.Add(new ColumnData(firstPiece.columnDataList[m].colorID, firstPiece.columnDataList[m].columnValue));
                    }
                }
            }

            // 创建列并设置位置
            CardColumn column = GameManager.instance.poolManager.GetHexaColumn();
            column.InitColumn();
            column.transform.SetParent(transform);
            column.transform.localPosition = new Vector3((i - 1) * 3.0f, 0, 0);
            column.cellHoder = this;
            column.positionInHoler = column.transform.localPosition;
            column.CreateColumn(mergePiece);
            hexaColumnList.Add(column);
            column.gameObject.SetActive(false);
            StartCoroutine(ColumnAppear(column.gameObject, i));
        }
    }

    // 检查持有区，用完后刷新新手牌
    public void CheckPiecesInHolder()
    {
        Debug.LogError("测试");
        /*
         
        currentSlots--;
        //Debug.Log("CURRENT SLOTS : " + currentSlots);
        if (currentSlots == 0)
        {
            currentSlots = 3;
            CreateNextPiece();
        }
        
        */
    }

    // 清空持有区所有列
    public void ClearCellHolder()
    {
        for (int i = 0; i < hexaColumnList.Count; i++)
        {
            hexaColumnList[i].ClearAllElements();
            hexaColumnList[i].cellHoder = null;
            hexaColumnList[i].currentBottomCell = null;
            GameManager.instance.poolManager.RemoveHexaColumn(hexaColumnList[i]);
        }

    }
    // ======================================================================
    // ✅ 找到14格区域里第一个空位（给待命区移动用）
    // ======================================================================
    public BottomCell FindFirstEmptyGrid()
    {
        foreach (var grid in bottomCellList)
        {
            if (grid.hexaColumn != null && grid.hexaColumn.hexaCellList.Count == 0)
                return grid;
        }
        return null;
    }
    // 洗牌：清空并重新生成手牌
    public void ShuffleHolder()
    {
        ClearCellHolder();
        currentSlots = 3;
        CreateFirstPiece();
    }

}