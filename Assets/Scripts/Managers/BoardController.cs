using System.Collections.Generic;
using DG.Tweening;
using Lofelt.NiceVibrations;
using UnityEngine;
/**
这是六边形合成 / 堆叠消除游戏的核心总控类，
是整个游戏玩法的心脏，负责拖拽、放置、合并、消除、胜利 / 失败判断、道具功能。

*/
public class BoardController : MonoBehaviour
{
    public LayerMask columnMask; // 六边形列的射线检测层级

    public LayerMask bottomMask; // 底部格子的射线检测层级

    public CardColumn currentCardColumn; // 当前正在拖拽的列

    public BottomCell currentHitBottomCell; // 当前检测到的底部格子

    public List<CardColumn> cardColumnsInMap; // 地图上所有的列

    private Vector3 mousePos; // 鼠标屏幕坐标

    private Vector3 mouseWorldPos; // 鼠标世界坐标

    public CellHolder cellHolder; // 底部持有区
    public StandbyHolder standbyHolder; // 待机持有区
    public enum BOARD_STATE
    {
        IDLE, // 空闲可操作
        PROCESSING // 处理中（合并/动画）
    };

    public BOARD_STATE currentState; // 当前棋盘状态

    private Vector3 lastMousePos; // 上一帧鼠标位置

    public ParticleSystem clearHexaColumVfx1; // 消除特效1

    public ParticleSystem clearHexaColumVfx2; // 消除特效2

    public FlyingStarRoot flyingStar; // 分数飞行效果


    // Start is called before the first frame update
    void Start()
    {

    }

    // 初始化棋盘控制器
    public void InitBoardController()
    {
        currentCardColumn = null;
        currentHitBottomCell = null;
        cardColumnsInMap = new List<CardColumn>();
        cellHolder.InitHolder();
        currentState = BOARD_STATE.IDLE;
    }


    // Update is called once per frame
    void Update()
    {
        // 锤子道具状态
        if (GameManager.instance.uiManager.gameView.currentState == GameView.BOOSTER_STATE.HAMMER)
        {
            if (Input.GetMouseButtonDown(0))
            {
                ClearColumn();
                return;
            }
        }

        // // 移动道具状态
        // if (GameManager.instance.uiManager.gameView.currentState == GameView.BOOSTER_STATE.MOVE)
        // {
        //     if (Input.GetMouseButtonDown(0))
        //     {
        //         PickHexaColumnInMaps();
        //     }


        //     if (Input.GetMouseButton(0))
        //     {
        //         if (GameManager.instance.currentGameState != GameManager.GAME_STATE.PLAYING)
        //             return;

        //         if (currentCardColumn != null)
        //         {
        //             DragCurrentColumn();
        //         }

        //     }

        //     if (Input.GetMouseButtonUp(0))
        //     {
        //         if (GameManager.instance.currentGameState != GameManager.GAME_STATE.PLAYING)
        //             return;

        //         if (GameManager.instance.boardController.currentHitBottomCell == null)
        //             ReleaseMovingCell();
        //         else
        //         {
        //             if (GameManager.instance.boardController.currentHitBottomCell.hexaColumn.hexaCellList.Count == 0)
        //                 PutColumnInNewPlace();
        //             else
        //                 ReleaseMovingCell();

        //         }
        //     }


        //     return;
        // }

        // 普通游戏输入
        if (Input.GetMouseButtonDown(0))
        {
            if (GameManager.instance.currentGameState != GameManager.GAME_STATE.PLAYING)
                return;

            PickHexaColumn();
            PickBottomCell();
        }


        if (Input.GetMouseButton(0))
        {
            if (GameManager.instance.currentGameState != GameManager.GAME_STATE.PLAYING)
                return;

            if (currentCardColumn == null)
                return;

            if (currentCardColumn != null)
            {
                // DragCurrentColumn();
            }

        }

        if (Input.GetMouseButtonUp(0))
        {

            if (GameManager.instance.currentGameState != GameManager.GAME_STATE.PLAYING)
                return;

            if (currentCardColumn == null)
                return;

            if (GameManager.instance.boardController.currentHitBottomCell == null)
                ReleaseFocusCell();
            else
            {
                // if (GameManager.instance.boardController.currentHitBottomCell.hexaColumn.hexaCellList.Count == 0)
                //     PutColumnInHolder();
                // else
                ReleaseFocusCell();

            }
        }

    }

    public bool PickHexaColumn()
    {
        if (cellHolder._isAnimating == true)
            return false;

        Debug.LogError($"PickHexaColumn 方法");
        bool isHitColumn = false;
        RaycastHit hit;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out hit, 100.0f, columnMask))
        {
            if (hit.transform.tag == "CellColumn")
            {
                currentCardColumn = hit.transform.GetComponent<CardColumn>();
                currentCardColumn.isSelected = true;
                CardCell cardCell = GetTopCardCell(currentCardColumn);
                if (cardCell != null)
                {
                    var curArea = cardCell.curArea;
                    Debug.LogError($"PickHexaColumn 获取到的卡牌 卡牌区域： {curArea}");
                    if (curArea == CardAreaType.Grid14)
                    {
                        Debug.LogError($"放入到缓存区域： {curArea}");

                        standbyHolder.MoveCardToStandby(cardCell);
                    }
                    else if (curArea == CardAreaType.Standby)
                    {
                        cellHolder.AddCardToEmptyGrid(cardCell);
                    }
                    else
                    {
                        cellHolder.AddCardToEmptyGrid(cardCell);
                    }

                    //测试 特效
                    // GameManager.instance.hammerExplosionVfx.transform.position = cardCell.transform.position + new Vector3(0.0f, 1.0f, 0.0f);
                    // GameManager.instance.hammerExplosionVfx.Play();

                }

                isHitColumn = true;
            }
        }

        return isHitColumn;
    }
    private CardCell GetTopCardCell(CardColumn column)
    {
        if (column == null) return null;

        CardCell[] cells = column.GetComponentsInChildren<CardCell>(true);
        if (cells == null || cells.Length == 0) return null;

        CardCell top = cells[0];
        foreach (var c in cells)
        {
            if (c.transform.position.y > top.transform.position.y)
                top = c;
        }
        return top;
    }



    // // 拾取地图上已有的列（移动道具用）
    // public bool PickHexaColumnInMaps()
    // {
    //     Debug.LogError($"PickHexaColumnInMaps方法");

    //     bool isHitColumn = false;
    //     RaycastHit hit;
    //     Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

    //     if (Physics.Raycast(ray, out hit, 100.0f, columnMask))
    //     {
    //         if (hit.transform.tag == "CellColumn")
    //         {
    //             // Debug.Log("You selected the " + hit.transform.name);

    //             if (hit.transform.GetComponent<CardColumn>().currentBottomCell != null)
    //             {
    //                 currentCardColumn = hit.transform.GetComponent<CardColumn>();
    //                 currentCardColumn.transform.SetParent(null);
    //                 currentCardColumn.ExtendColliderHeight();
    //                 isHitColumn = true;
    //                 currentCardColumn.isSelected = true;
    //                 MoveToDragPos();

    //             }
    //         }

    //     }

    //     return isHitColumn;
    // }

    // 拾取底部格子（解锁用）
    public void PickBottomCell()
    {
        RaycastHit hit;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out hit, 100.0f, bottomMask))
        {
            if (hit.transform.tag == "BottomCell")
            {
                //Debug.Log("You selected the " + hit.transform.name);

                if (hit.transform.GetComponent<BottomCell>() != null)
                {
                    BottomCell bottomCell = hit.transform.GetComponent<BottomCell>();
                    //bottomCell.GetNearCells();
                    if (bottomCell.isLock)
                    {
                        bottomCell.UnLockCell();
                    }
                }
            }

        }

    }

    // // 拖拽当前列跟随鼠标
    // private void DragCurrentColumn()
    // {
    //     mousePos = new Vector3(Input.mousePosition.x, Input.mousePosition.y, Camera.main.WorldToScreenPoint(currentCardColumn.transform.position).z);
    //     mouseWorldPos = Camera.main.ScreenToWorldPoint(mousePos);
    //     Vector3 offsetAnchor = new Vector3(mouseWorldPos.x, 2.5f, mouseWorldPos.z) - lastMousePos;
    //     currentCardColumn.transform.localPosition += offsetAnchor;
    //     lastMousePos = new Vector3(mouseWorldPos.x, 2.5f, mouseWorldPos.z);
    // }

    // 设置拖拽起始位置
    private void MoveToDragPos()
    {
        /*
        mousePos = new Vector3(Input.mousePosition.x, Input.mousePosition.y, Camera.main.WorldToScreenPoint(currentHexaColumn.transform.position).z);
        mouseWorldPos = Camera.main.ScreenToWorldPoint(mousePos);
        lastMousePos = new Vector3(mouseWorldPos.x, 2.5f, mouseWorldPos.z);
        currentHexaColumn.MoveToTarget(new Vector3(mouseWorldPos.x, 2.5f, mouseWorldPos.z));
        */
        mousePos = new Vector3(Input.mousePosition.x, Input.mousePosition.y, Camera.main.WorldToScreenPoint(currentCardColumn.transform.position).z);
        mouseWorldPos = Camera.main.ScreenToWorldPoint(mousePos);
        lastMousePos = new Vector3(mouseWorldPos.x, 2.5f, mouseWorldPos.z);
        currentCardColumn.transform.localPosition = lastMousePos;
    }

    // 释放拖拽，回到持有区
    private void ReleaseFocusCell()
    {
        if (currentCardColumn != null)
        {
            currentCardColumn.MoveBack();
            currentCardColumn.isSelected = false;
            currentCardColumn = null;

        }

        if (currentHitBottomCell != null)
        {
            currentHitBottomCell.UnSelectCell();
            currentHitBottomCell = null;
        }
    }

    // 释放拖拽，回到原地图位置
    private void ReleaseMovingCell()
    {
        if (currentCardColumn != null)
        {
            currentCardColumn.MoveToLastBottom();
            currentCardColumn.isSelected = false;
            currentCardColumn = null;

        }

        if (currentHitBottomCell != null)
        {
            currentHitBottomCell.UnSelectCell();
            currentHitBottomCell = null;
        }
    }

    // 将列放置到地图空位
    public void PutColumnInHolder()
    {
        AudioManager.instance.columnPlaceSfx.Play();

        // if (GameManager.instance.levelIndex == 1)
        //     GameManager.instance.uiManager.gameView.DisableArrow();


        if (AudioManager.instance.hapticState == 1)
            HapticPatterns.PlayPreset(HapticPatterns.PresetType.MediumImpact);

        currentHitBottomCell.hexaColumn.AddCellColumn(currentCardColumn);
        currentHitBottomCell.UnSelectCell();
        cardColumnsInMap.Add(GameManager.instance.boardController.currentHitBottomCell.hexaColumn);
        currentHitBottomCell.hexaColumn.cellHoder = null;
        cellHolder.CheckPiecesInHolder();

        currentCardColumn.isSelected = false;
        cellHolder.hexaColumnList.Remove(currentCardColumn);

        currentCardColumn.cellHoder = null;
        currentCardColumn.currentBottomCell = null;
        currentCardColumn.EmptyColumnData();
        GameManager.instance.poolManager.RemoveHexaColumn(currentCardColumn);
        currentCardColumn = null;
        if (currentState == BOARD_STATE.IDLE)
        {
            currentState = BOARD_STATE.PROCESSING;
            currentHitBottomCell.GetNearCells();
            currentHitBottomCell = null;
            CleanHexaMap();
        }
        else
        {
            currentHitBottomCell = null;
        }

    }

    // 将列放到新位置（移动道具）
    public void PutColumnInNewPlace()
    {
        GameManager.instance.uiManager.gameView.SubMoveValue();
        GameManager.instance.uiManager.gameView.CloseMove();
        AudioManager.instance.columnPlaceSfx.Play();

        if (AudioManager.instance.hapticState == 1)
            HapticPatterns.PlayPreset(HapticPatterns.PresetType.MediumImpact);

        currentHitBottomCell.hexaColumn.AddMovingCells(currentCardColumn);
        currentCardColumn.EmptyColumnData();
        currentHitBottomCell.UnSelectCell();
        currentCardColumn.transform.SetParent(currentCardColumn.currentBottomCell.transform);
        currentCardColumn.transform.localPosition = Vector3.zero;
        currentCardColumn.isSelected = false;
        currentCardColumn = null;
        if (currentState == BOARD_STATE.IDLE)
        {
            currentState = BOARD_STATE.PROCESSING;
            currentHitBottomCell.GetNearCells();
            currentHitBottomCell = null;
            CleanHexaMap();
        }
        else
        {
            currentHitBottomCell = null;
        }

    }


    // 移除空的列对象
    public void RemoveEmptyElements()
    {
        List<CardColumn> emptyElements = new List<CardColumn>();

        for (int j = 0; j < GameManager.instance.boardController.cardColumnsInMap.Count; j++)
        {
            if (GameManager.instance.boardController.cardColumnsInMap[j].hexaCellList.Count == 0)
            {
                emptyElements.Add(GameManager.instance.boardController.cardColumnsInMap[j]);
            }
        }

        for (int i = 0; i < emptyElements.Count; i++)
        {
            for (int j = 0; j < GameManager.instance.boardController.cardColumnsInMap.Count; j++)
            {
                if (emptyElements[i] == GameManager.instance.boardController.cardColumnsInMap[j])
                {
                    GameManager.instance.boardController.cardColumnsInMap.RemoveAt(j);
                }
            }
        }
    }

    // 清理地图，执行合并逻辑
    private void CleanHexaMap()
    {
        int nearCellMaxCount = 0;
        int cellIndexHasMaxNear = -1;

        for (int i = 0; i < GameManager.instance.boardController.cardColumnsInMap.Count; i++)
        {
            if (GameManager.instance.boardController.cardColumnsInMap[i].currentBottomCell.nearCellList.Count > nearCellMaxCount)
            {
                nearCellMaxCount = GameManager.instance.boardController.cardColumnsInMap[i].currentBottomCell.nearCellList.Count;
                cellIndexHasMaxNear = i;
            }
        }

        //Debug.Log("MAX NEAR COUNT " + nearCellMaxCount);
        if (cellIndexHasMaxNear >= 0)
        {
            TransferDoubleCells(GameManager.instance.boardController.cardColumnsInMap[cellIndexHasMaxNear],
                GameManager.instance.boardController.cardColumnsInMap[cellIndexHasMaxNear].currentBottomCell.nearCellList[0].hexaColumn);
            return;
        }

        currentState = BOARD_STATE.IDLE;
        CheckSlotsInMap();
    }

    // 检查地图是否填满，填满则游戏失败
    private void CheckSlotsInMap()
    {
        int slotsInMap = 0;

        for (int i = 0; i < GameManager.instance.boardGenerator.bottomCellList.Count; i++)
        {
            if (GameManager.instance.boardGenerator.bottomCellList[i].hexaColumn.hexaCellList.Count > 0)
            {
                slotsInMap++;
            }
        }

        if (GameManager.instance.boardGenerator.currentMapSlots == slotsInMap)
        {
            Debug.Log("Game Over");
            GameManager.instance.ShowGameLose();
        }



    }

    // 消除三列（失败重试用）
    public void DestroyThreeColums()
    {
        int totalColumnDestroy = 0;

        for (int i = 0; i < GameManager.instance.boardGenerator.bottomCellList.Count; i++)
        {
            if (GameManager.instance.boardGenerator.bottomCellList[i].hexaColumn.hexaCellList.Count > 0)
            {
                totalColumnDestroy++;

                DestroyColumnByHammer(GameManager.instance.boardGenerator.bottomCellList[i].hexaColumn);

                if (totalColumnDestroy >= 3)
                    break;
            }
        }
    }

    // 锤子消除一列
    private void DestroyColumnByHammer(CardColumn column)
    {
        GameManager.instance.hammerExplosionVfx.transform.position = column.hexaCellList[0].transform.position + new Vector3(0.0f, 1.0f, 0.0f);
        GameManager.instance.hammerExplosionVfx.Play();

        for (int j = 0; j < column.hexaCellList.Count; j++)
        {
            GameManager.instance.poolManager.RemoveHexaCell(column.hexaCellList[j]);
        }
        column.hexaCellList.Clear();
        column.currentHexaColumnData.columnDataList.Clear();
        column.cellColorList.Clear();
        column.topColorID = -1;
        GameManager.instance.uiManager.gameView.SubHammerValue();
        GameManager.instance.uiManager.gameView.CloseHammer();
        AudioManager.instance.hammerSound.Play();

        if (AudioManager.instance.hapticState == 1)
            HapticPatterns.PlayPreset(HapticPatterns.PresetType.HeavyImpact);
    }


    // 刷新所有相邻格子数据
    private void RefreshAllNearCells()
    {
        for (int i = 0; i < GameManager.instance.boardController.cardColumnsInMap.Count; i++)
        {
            GameManager.instance.boardController.cardColumnsInMap[i].currentBottomCell.GetNearCells();
        }
    }


    // 把一列的顶层移动到另一列（合并）
    private void TransferDoubleCells(CardColumn cell1, CardColumn cell2)
    {
        int sizeOfColumn1 = cell1.cellColorList.Count;
        //cell2 to cell1
        int sizeOfLastPart2 = cell2.currentHexaColumnData.columnDataList[cell2.currentHexaColumnData.columnDataList.Count - 1].columnValue;

        int sizeOfColumn2 = cell2.cellColorList.Count;

        for (int i = 0; i < sizeOfLastPart2; i++)
        {
            cell2.hexaCellList[sizeOfColumn2 - 1 - i].transform.SetParent(cell1.transform);
            //cell2.hexaCellList[sizeOfColumn2 - sizeOfLastPart2 + i].transform.localPosition = new Vector3(0, 0.25f * (1 + i + sizeOfColumn1), 0);
            MoveCell(cell2.hexaCellList[sizeOfColumn2 - 1 - i].transform, new Vector3(0, 0.25f * (1 + i + sizeOfColumn1), 0), i, sizeOfLastPart2 - 1, cell1, cell2);
        }
    }

    // 移动单个格子的抛物线动画
    private void MoveCell(Transform cell, Vector3 targetPos, int queue, int lastQueue, CardColumn cell1, CardColumn cell2)
    {

        List<Vector3> arcPoint = new List<Vector3>();

        for (int i = 0; i < 10; i++)
        {
            arcPoint.Add(SampleParabola(cell.localPosition, targetPos, 4.0f, (float)i / 9.0f));
        }

        cell.DOLocalPath(arcPoint.ToArray(), 0.5f, PathType.Linear).SetDelay((float)queue * 0.05f).SetLoops(1).SetEase(Ease.Linear).OnComplete(() =>
        {
            AudioManager.instance.columnJumpSfx.Play();
            if (queue == lastQueue)
            {
                //Debug.Log("End Transfer");
                cell1.Pop(cell2);
                cell2.Push();
                if (!CheckTopLayer(cell1))
                {
                    RefreshAllNearCells();
                    CleanHexaMap();
                }
                else
                {
                    //Debug.Log("FULL STACK");
                    ClearTopLayer(cell1);
                }
            }

        });

        if (cell1.currentBottomCell.column == cell2.currentBottomCell.column)
        {
            if (cell1.currentBottomCell.row > cell2.currentBottomCell.row)
                cell.DOLocalRotate(new Vector3(180, 0, 0), 0.5f).SetRelative().SetDelay((float)queue * 0.05f).SetEase(Ease.Linear).OnComplete(() =>
                {

                    cell.transform.localRotation = Quaternion.Euler(0, 0, 0);

                });
            else
                cell.DOLocalRotate(new Vector3(-180, 0, 0), 0.5f).SetRelative().SetDelay((float)queue * 0.05f).SetEase(Ease.Linear).OnComplete(() =>
                {

                    cell.transform.localRotation = Quaternion.Euler(0, 0, 0);

                });
        }

        else
        {
            if (cell1.currentBottomCell.column > cell2.currentBottomCell.column)
                cell.DOLocalRotate(new Vector3(0, 0, -180), 0.5f).SetRelative().SetDelay((float)queue * 0.05f).SetEase(Ease.Linear).OnComplete(() =>
                {

                    cell.transform.localRotation = Quaternion.Euler(0, 0, 0);

                });
            else
                cell.DOLocalRotate(new Vector3(0, 0, 180), 0.5f).SetRelative().SetDelay((float)queue * 0.05f).SetEase(Ease.Linear).OnComplete(() =>
                {

                    cell.transform.localRotation = Quaternion.Euler(0, 0, 0);

                });
        }

    }


    // 检查顶层是否达到10个（可消除）
    private bool CheckTopLayer(CardColumn cell)
    {
        bool isFull = false;

        int dataCount = cell.currentHexaColumnData.columnDataList.Count;
        int topSize = cell.currentHexaColumnData.columnDataList[dataCount - 1].columnValue;

        if (topSize >= 10)
        {
            isFull = true;
        }

        return isFull;
    }

    // 消除顶层满的部分
    private void ClearTopLayer(CardColumn cell)
    {
        int dataCount = cell.currentHexaColumnData.columnDataList.Count;
        int topSize = cell.currentHexaColumnData.columnDataList[dataCount - 1].columnValue;

        for (int i = 0; i < topSize; i++)
        {
            //Debug.Log("CLEAR ELEMENT " + (dataCount - topSize + i) + " TOP SIZE " + topSize);
            RemoveElementInTop(cell.hexaCellList[cell.hexaCellList.Count - 1 - i].transform, i, topSize - 1, cell);
            //cell.hexaCellList[cell.hexaCellList.Count - topSize + i].gameObject.SetActive(false);
        }
    }

    // 顶部格子消除动画
    private void RemoveElementInTop(Transform element, int queue, int lastQueue, CardColumn cell)
    {
        element.DOScale(Vector3.zero, 0.15f).SetDelay((float)queue * 0.15f).SetEase(Ease.Linear).OnComplete(() =>
        {
            AudioManager.instance.columnSellSfx.Play();
            int dataCount = cell.currentHexaColumnData.columnDataList.Count;
            int topSize = cell.currentHexaColumnData.columnDataList[dataCount - 1].columnValue;
            if (queue == 0)
            {
                if (!clearHexaColumVfx1.gameObject.activeSelf)
                    clearHexaColumVfx1.gameObject.SetActive(true);
                clearHexaColumVfx1.transform.position = element.position;
                clearHexaColumVfx1.Play();
                flyingStar.SpawnStar(element.position);
                GameManager.instance.boardGenerator.currentGoalNumber += topSize;
                GameManager.instance.uiManager.gameView.UpdateGoalBar();
            }


            if (queue == lastQueue)
            {


                if (cell.currentHexaColumnData.columnDataList.Count == 1)
                {
                    if (!clearHexaColumVfx2.gameObject.activeSelf)
                        clearHexaColumVfx2.gameObject.SetActive(true);
                    clearHexaColumVfx2.transform.position = element.position;
                    clearHexaColumVfx2.Play();
                }

                for (int i = 0; i < topSize; i++)
                {
                    //Destroy(cell.hexaCellList[cell.hexaCellList.Count - 1].gameObject);
                    GameManager.instance.poolManager.RemoveHexaCell(cell.hexaCellList[cell.hexaCellList.Count - 1]);
                    cell.hexaCellList.RemoveAt(cell.hexaCellList.Count - 1);
                    cell.cellColorList.RemoveAt(cell.cellColorList.Count - 1);

                }

                cell.currentHexaColumnData.columnDataList.RemoveAt(cell.currentHexaColumnData.columnDataList.Count - 1);


                if (cell.hexaCellList.Count == 0)
                {
                    //Debug.Log("CLEAR ALL ELEMENT");
                    cell.topColorID = -1;
                    RemoveEmptyElements();
                }
                else
                {
                    cell.topColorID = cell.currentHexaColumnData.columnDataList[cell.currentHexaColumnData.columnDataList.Count - 1].colorID;
                }

                if (GameManager.instance.boardGenerator.currentGoalNumber >= GameManager.instance.boardGenerator.goalNumber)
                {
                    GameManager.instance.ShowGameWin();
                }
                else
                {
                    RefreshAllNearCells();
                    CleanHexaMap();
                }

            }



        });
    }

    // 锤子点击消除列
    private void ClearColumn()
    {
        RaycastHit hit;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out hit, 100.0f, bottomMask))
        {
            if (hit.transform.tag == "BottomCell")
            {
                //Debug.Log("You selected the " + hit.transform.name);

                if (hit.transform.GetComponent<BottomCell>() != null)
                {
                    BottomCell bottomCell = hit.transform.GetComponent<BottomCell>();
                    //bottomCell.GetNearCells();
                    if (bottomCell.hexaColumn.hexaCellList.Count > 0)
                    {
                        DestroyColumnByHammer(bottomCell.hexaColumn);
                    }


                }
            }

        }
    }

    // 清空整个棋盘
    public void ClearBoard()
    {
        for (int i = 0; i < cardColumnsInMap.Count; i++)
            cardColumnsInMap[i].ClearAllElements();
    }

    // 棋盘旋转动画
    public void RotateAnim()
    {
        transform.DOLocalRotate(new Vector3(0, 360, 0), 2.0f).SetRelative().SetLoops(1).SetEase(Ease.Linear).OnComplete(() =>
        {

            transform.transform.localRotation = Quaternion.Euler(0, 0, 0);
            GameManager.instance.boardGenerator.ClearMap();

        });
    }

    // 抛物线工具方法
    Vector3 SampleParabola(Vector3 start, Vector3 end, float height, float t)
    {
        if (Mathf.Abs(start.y - end.y) < 0.1f)
        {
            //start and end are roughly level, pretend they are - simpler solution with less steps
            Vector3 travelDirection = end - start;
            Vector3 result = start + t * travelDirection;
            result.y += Mathf.Sin(t * Mathf.PI) * height;
            return result;
        }
        else
        {
            //start and end are not level, gets more complicated
            Vector3 travelDirection = end - start;
            Vector3 levelDirection = end - new Vector3(start.x, end.y, start.z);
            Vector3 right = Vector3.Cross(travelDirection, levelDirection);
            //Vector3 up = Vector3.Cross(right, travelDirection);
            Vector3 up = Vector3.Cross(right, levelDirection);
            if (end.y > start.y) up = -up;
            Vector3 result = start + t * travelDirection;
            result += (Mathf.Sin(t * Mathf.PI) * height) * up.normalized;
            return result;
        }
    }
}