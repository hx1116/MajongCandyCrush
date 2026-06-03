using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/**
这是六边形网格游戏的地图生成核心类，
负责读取配置、生成棋盘网格、布置格子、控制相机、清理地图，
根据配置文件（ScriptableObject）动态生成六边形网格地图，布置可放置方块的底座格子，并自动调整相机视角。


*/
public class BoardGenerator : MonoBehaviour
{
    public float cellSpacing; // 格子间距

    public float XtileDistance; // X方向格子距离

    public float ZtileDistance; // Z方向格子距离

    public MapDataLevelConfigSO levelConfig; // 关卡配置文件

    public GameObject prefab_winStreakPower; // 连胜道具特效

    public Transform cellHolder; // 格子父物体

    public const int maxCountOfMapFile = 174; // 最大地图文件数量

    private int maxRow; // 最大行数

    public int goalNumber; // 目标消除数量

    public int currentGoalNumber; // 当前已消除数量

    public int widthOfMap; // 地图宽度

    public int heighOfMap; // 地图高度

    public int currentMapSlots; // 当前地图格子总数

    public List<BottomCell> bottomCellList; // 所有底部格子列表

    private List<int> fullMahjongDeck = new List<int>();

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    // 初始化地图生成器
    public void InitBoardGenerator()
    {
        currentGoalNumber = 0;
        goalNumber = 0;
        widthOfMap = 0;
        maxRow = 0;

        CreateMahjongDeck();
        GenMap();
    }

    // 生成地图
    public void GenMap()
    {
        levelConfig = Resources.Load("levels/map_" + GameManager.instance.levelIndex.ToString()) as MapDataLevelConfigSO;

        bottomCellList = new List<BottomCell>();

        for (int i = 0; i < levelConfig.LevelData.Cells.Count; i++)
        {
            BottomCell bottomCell = GameManager.instance.poolManager.GetBottomCell();
            bottomCell.transform.SetParent(transform);
            bottomCell.row = levelConfig.LevelData.Cells[i].Row;
            bottomCell.column = levelConfig.LevelData.Cells[i].Col;
            

            int oddColumn = levelConfig.LevelData.Cells[i].Col % 2;
            if (oddColumn == 0)
            {
                bottomCell.transform.localPosition = new Vector3(levelConfig.LevelData.Cells[i].Col * XtileDistance, 0.0f,
                    levelConfig.LevelData.Cells[i].Row * ZtileDistance);
            }
            else
            {
                bottomCell.transform.localPosition = new Vector3(levelConfig.LevelData.Cells[i].Col * XtileDistance, 0.0f,
                        levelConfig.LevelData.Cells[i].Row * ZtileDistance + ZtileDistance * 0.5f);
            }
            
            if (levelConfig.LevelData.Cells[i].State == EnumStateOfBottomCell.RV)
                bottomCell.InitBottomCell(true);
            else
                bottomCell.InitBottomCell(false);

            bottomCell.CreateColumn();
            bottomCellList.Add(bottomCell);
        }

        DistributeCardsToCells();

        SetCam();
        goalNumber = levelConfig.Goals[0].Target;
        currentMapSlots = levelConfig.LevelData.Cells.Count;
    }

    private void CreateMahjongDeck()
    {
        fullMahjongDeck.Clear();
        AddMahjong(1,9);
        AddMahjong(11,19);
        AddMahjong(21,29);
        AddMahjong(31,34);
        AddMahjong(41,43);
    }

    private void AddMahjong(int start, int end)
    {
        for (int id = start; id <= end; id++)
        {
            for (int i = 0; i < 4; i++)
            {
                fullMahjongDeck.Add(id);
            }
        }
    }

    private void DistributeCardsToCells()
    {
        while (fullMahjongDeck.Count > 0)
        {
            int cardIndex = Random.Range(0, fullMahjongDeck.Count);
            int cardID = fullMahjongDeck[cardIndex];
            fullMahjongDeck.RemoveAt(cardIndex);

            int cellIndex = Random.Range(0, bottomCellList.Count);
            BottomCell targetCell = bottomCellList[cellIndex];

            CardCell cell = GameManager.instance.poolManager.GetHexaCell();
            cell.transform.SetParent(targetCell.hexaColumn.transform);
            cell.transform.localPosition = new Vector3(0, 0.25f * targetCell.hexaColumn.transform.childCount, 0);
            cell.transform.localRotation = Quaternion.identity;
            cell.transform.localScale = Vector3.one;
            cell.gameObject.SetActive(true);
            cell.curArea = CardAreaType.Init; // 设置卡牌当前区域为初始区

            // ==========================
            // 修复越界！最终方案！
            // ==========================
            int realIndex = GetColorListIndex(cardID);
            cell.InitCell(realIndex);
        }
    }

    // ======================================================
    // 把麻将ID 转换成 colorList 的正确下标
    // 【34种 → 0~33】
    // ======================================================
    private int GetColorListIndex(int cardID)
    {
        List<int> idOrder = new List<int>()
        {
            1,2,3,4,5,6,7,8,9,
            11,12,13,14,15,16,17,18,19,
            21,22,23,24,25,26,27,28,29,
            31,32,33,34,
            41,42,43
        };

        return idOrder.IndexOf(cardID);
    }

    // 清空地图所有对象并回收到对象池
    public void ClearMap()
    {
        for (int i = 0; i < bottomCellList.Count; i++)
        {
            bottomCellList[i].hexaColumn.ClearAllElements();
            bottomCellList[i].hexaColumn.cellHoder = null;
            bottomCellList[i].hexaColumn.currentBottomCell = null;
            GameManager.instance.poolManager.RemoveHexaColumn(bottomCellList[i].hexaColumn);

            bottomCellList[i].hexaColumn = null;
            GameManager.instance.poolManager.RemoveBottomCell(bottomCellList[i]);
        }
        bottomCellList.Clear();
    }

    // 根据地图大小自动设置相机尺寸和位置
    private void SetCam()
    {
        if (widthOfMap == 2)
        {
            Camera.main.orthographicSize = 11;
            cellHolder.transform.localPosition = new Vector3(0.0f, 0.0f, -7.5f);
        }
        else if (widthOfMap == 3)
        {
            Camera.main.orthographicSize = 14;
            cellHolder.transform.localPosition = new Vector3(0.0f, 0.0f, -8.5f);
        }
        else
        {
            Camera.main.orthographicSize = 11;
            cellHolder.transform.localPosition = new Vector3(0.0f, 0.0f, -7.5f);
        }

        if (heighOfMap == 2)
        {
            Camera.main.orthographicSize = 11;
            cellHolder.transform.localPosition = new Vector3(0.0f, 0.0f, -7.5f);
        }
        else if (heighOfMap == 3)
        {
            Camera.main.orthographicSize = 13;
            cellHolder.transform.localPosition = new Vector3(0.0f, 0.0f, -9.25f);
        }
        else
        {
            Camera.main.orthographicSize = 11;
            cellHolder.transform.localPosition = new Vector3(0.0f, 0.0f, -7.5f);
        }
    }
}