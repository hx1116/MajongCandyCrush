using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 对象池管理器，负责预生成、复用、回收游戏对象，提升性能
public class PoolManager : MonoBehaviour
{
    public Transform poolParent = null; // 对象池父物体

    // 底部格子（BottomCell）对象池
    [Range(1, 30)]
    public int initBottomCellAmount; // 初始生成数量
    [HideInInspector]
    public List<BottomCell> bottomCellPools = null; // 对象池列表
    public BottomCell bottomCellPrefab; // 预制体

    // 六边形单元格（HexaCell）对象池
    [Range(1, 50)]
    public int initHexCellAmount;
    [HideInInspector]
    public List<CardCell> hexaCellPools = null;
    public CardCell hexaCellPrefab;

    // 六边形列（HexaColumn）对象池
    [Range(1, 30)]
    public int initHexaColumnAmount;
    [HideInInspector]
    public List<CardColumn> hexaColumnPools = null;
    public CardColumn hexaColumnPrefab;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    // 初始化所有对象池
    #region INIT POOL
    public void InitPool()
    {
        // 初始化 BottomCell 对象池
        bottomCellPools = new List<BottomCell>();

        for (int i = 0; i < initBottomCellAmount; i++)
        {
            BottomCell bottomCell = Instantiate(bottomCellPrefab);
            bottomCell.transform.SetParent(poolParent);
            bottomCell.transform.localPosition = Vector3.zero;
            bottomCell.transform.localRotation = Quaternion.Euler(0, 0, 0);
            bottomCell.transform.localScale = Vector3.one;
            bottomCell.gameObject.SetActive(false);
            bottomCellPools.Add(bottomCell);
        }

        // 初始化 HexaCell 对象池
        hexaCellPools = new List<CardCell>();

        for (int i = 0; i < initHexCellAmount; i++)
        {
            CardCell hexaCell = Instantiate(hexaCellPrefab);
            hexaCell.transform.SetParent(poolParent);
            hexaCell.transform.localPosition = Vector3.zero;
            hexaCell.transform.localRotation = Quaternion.Euler(0, 0, 0);
            hexaCell.transform.localScale = Vector3.one;
            hexaCell.gameObject.SetActive(false);
            hexaCellPools.Add(hexaCell);
        }

        // 初始化 HexaColumn 对象池
        hexaColumnPools = new List<CardColumn>();

        for (int i = 0; i < initHexaColumnAmount; i++)
        {
            CardColumn hexaColumn = Instantiate(hexaColumnPrefab);
            hexaColumn.transform.SetParent(poolParent);
            hexaColumn.transform.localPosition = Vector3.zero;
            hexaColumn.transform.localRotation = Quaternion.Euler(0, 0, 0);
            hexaColumn.transform.localScale = Vector3.one;
            hexaColumn.gameObject.SetActive(false);
            hexaColumnPools.Add(hexaColumn);
        }
    }
    #endregion

    // BottomCell 对象池获取与回收
    #region BOTTOM CELL POOL
    public BottomCell GetBottomCell()
    {
        BottomCell bottomCell = null;

        // 池子里有可用对象，直接取
        if (bottomCellPools.Count > 0)
        {
            bottomCell = bottomCellPools[0];
            bottomCellPools.RemoveAt(0);
            bottomCell.transform.SetParent(null);
            bottomCell.gameObject.SetActive(true);
        }
        // 池子空了，实例化新对象
        else
        {
            bottomCell = Instantiate(bottomCellPrefab);
            bottomCell.transform.SetParent(null);
            bottomCell.gameObject.SetActive(true);
            bottomCell.transform.localPosition = Vector3.zero;
            bottomCell.transform.localRotation = Quaternion.Euler(0, 0, 0);
            bottomCell.transform.localScale = Vector3.one;
        }

        return bottomCell;
    }

    // 回收 BottomCell 到对象池
    public void RemoveBottomCell(BottomCell bottomCell)
    {
        bottomCell.transform.SetParent(poolParent);
        bottomCell.transform.localPosition = Vector3.zero;
        bottomCell.transform.localRotation = Quaternion.Euler(0, 0, 0);
        bottomCell.transform.localScale = Vector3.one;
        bottomCell.gameObject.SetActive(false);
        bottomCellPools.Add(bottomCell);
    }
    #endregion

    // HexaCell 对象池获取与回收
    #region HEXA CELL POOL
    public CardCell GetHexaCell()
    {
        CardCell hexaCell = null;

        if (hexaCellPools.Count > 0)
        {
            hexaCell = hexaCellPools[0];
            hexaCellPools.RemoveAt(0);
            hexaCell.transform.SetParent(null);
            hexaCell.gameObject.SetActive(true);
        }
        else
        {
            hexaCell = Instantiate(hexaCellPrefab);
            hexaCell.transform.SetParent(null);
            hexaCell.gameObject.SetActive(true);
            hexaCell.transform.localPosition = Vector3.zero;
            hexaCell.transform.localRotation = Quaternion.Euler(0, 0, 0);
            hexaCell.transform.localScale = Vector3.one;
        }

        return hexaCell;
    }

    public void RemoveHexaCell(CardCell hexaCell)
    {
        hexaCell.transform.SetParent(poolParent);
        hexaCell.transform.localPosition = Vector3.zero;
        hexaCell.transform.localRotation = Quaternion.Euler(0, 0, 0);
        hexaCell.transform.localScale = Vector3.one;
        hexaCell.gameObject.SetActive(false);
        hexaCellPools.Add(hexaCell);
    }
    #endregion

    // HexaColumn 对象池获取与回收
    #region HEXA COLUMN POOL
    public CardColumn GetHexaColumn()
    {
        CardColumn hexaColumn = null;

        if (hexaColumnPools.Count > 0)
        {
            hexaColumn = hexaColumnPools[0];
            hexaColumnPools.RemoveAt(0);
            hexaColumn.transform.SetParent(null);
            hexaColumn.gameObject.SetActive(true);
        }
        else
        {
            hexaColumn = Instantiate(hexaColumnPrefab);
            hexaColumn.transform.SetParent(null);
            hexaColumn.gameObject.SetActive(true);
            hexaColumn.transform.localPosition = Vector3.zero;
            hexaColumn.transform.localRotation = Quaternion.Euler(0, 0, 0);
            hexaColumn.transform.localScale = Vector3.one;
        }

        return hexaColumn;
    }

    public void RemoveHexaColumn(CardColumn hexaColumn)
    {
        hexaColumn.transform.SetParent(poolParent);
        hexaColumn.transform.localPosition = Vector3.zero;
        hexaColumn.transform.localRotation = Quaternion.Euler(0, 0, 0);
        hexaColumn.transform.localScale = Vector3.one;
        hexaColumn.gameObject.SetActive(false);
        hexaColumnPools.Add(hexaColumn);
    }
    #endregion
}