using System.Collections;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using UnityEngine;
using static AdsControl;
using UnityEngine.Advertisements;

/// <summary>
/// 底部格子（地图上的插槽）
/// 功能：
/// 1. 作为六边形列的放置位置
/// 2. 管理锁定/解锁状态（看广告解锁）
/// 3. 检测相邻6个方向的BottomCell
/// 4. 选中/取消选中的视觉表现
/// </summary>
public class BottomCell : MonoBehaviour
{
    [Header("地图位置信息")]
    [HideInInspector]
    public int row;        // 行号（地图布局用）

    [HideInInspector]
    public int column;     // 列号（地图布局用）

    [Header("关联的六边形列")]
    // 当前这个底部格子上放置的六边形列
    public CardColumn hexaColumn;

    [Header("视觉与材质")]
    public MeshRenderer meshRenderer;       // 渲染组件
    public Material cellMaterial;            // 默认材质
    public Material cellSelectedMaterial;    // 选中时材质
    public Material lockMaterial;            // 锁定时材质

    [Header("锁定状态")]
    public GameObject lockObj;   // 锁定显示的对象（锁图标）
    public bool isLock;          // 是否锁定

    // ====================== 生命周期 ======================
    void Start()
    {
        
    }

    void Update()
    {
        
    }

    /// <summary>
    /// 创建一个空的六边形列，挂载在当前底部格子上
    /// </summary>
    public void CreateColumn()
    {
        hexaColumn = GameManager.instance.poolManager.GetHexaColumn();
        hexaColumn.InitColumn();
        hexaColumn.transform.SetParent(transform);
        hexaColumn.transform.localPosition = Vector3.zero;
        hexaColumn.currentBottomCell = this;
    }

    /// <summary>
    /// 初始化底部格子（设置锁定状态、清空数据）
    /// </summary>
    public void InitBottomCell(bool isLockCell)
    {
        nearCellList = new List<BottomCell>();
        UnSelectCell();
        isLock = isLockCell;

        if (isLock)
            LockCell();
        else
            OpenCell();
    }

    /// <summary>
    /// 清空关联的六边形列
    /// </summary>
    public void ClearBottomCell()
    {
        hexaColumn = null;
    }    

    /// <summary>
    /// 选中当前格子（拖拽放置时高亮）
    /// </summary>
    public void SelectCell()
    {
        meshRenderer.material = cellSelectedMaterial;
        meshRenderer.transform.localPosition = new Vector3(0, 0.25f, 0);
    }

    /// <summary>
    /// 取消选中（恢复默认样式）
    /// </summary>
    public void UnSelectCell()
    {
        meshRenderer.material = cellMaterial;
        meshRenderer.transform.localPosition = new Vector3(0, 0.0f, 0);
    }

    /// <summary>
    /// 锁定格子（显示锁、不可放置）
    /// </summary>
    private void LockCell()
    {
        meshRenderer.material = lockMaterial;
        lockObj.SetActive(true);
    }

    /// <summary>
    /// 解锁格子（可放置）
    /// </summary>
    private void OpenCell()
    {
        isLock = false;
        meshRenderer.material = cellMaterial;
        lockObj.SetActive(false);
    }

    /// <summary>
    /// 外部调用解锁：看广告解锁
    /// </summary>
    public void UnLockCell()
    {
        if (GameManager.instance.currentGameState != GameManager.GAME_STATE.PLAYING)
            return;

        WatchAds();
    }

    [Header("相邻格子检测")]
    public LayerMask bottomMask;
    public List<BottomCell> nearCellList;  // 相邻且颜色相同、可合并的格子列表

    /// <summary>
    /// 检测6个方向相邻的BottomCell
    /// 只收集：有列 + 顶部颜色相同 + 颜色不为-1
    /// </summary>
    public void GetNearCells()
    {
        nearCellList.Clear();

        // 六边形6个方向，每60度检测一次
        for(int i = 0; i < 6; i++)
        {
            Ray ray = new Ray(transform.position, Quaternion.Euler(0, 60.0f * i, 0) * transform.forward);
            RaycastHit hitData;

            if (Physics.Raycast(ray, out hitData, 1.5f, bottomMask))
            {
                BottomCell nearCell = hitData.transform.GetComponent<BottomCell>();
                
                // 只有相邻列有格子、顶部颜色相同、且颜色有效时才加入合并列表
                if(nearCell.hexaColumn.hexaCellList.Count > 0 &&
                   nearCell.hexaColumn.topColorID == hexaColumn.topColorID &&
                   nearCell.hexaColumn.topColorID != -1)
                {
                    nearCellList.Add(hitData.transform.GetComponent<BottomCell>());
                }
            }
        }
    }

    #region ====================== 广告解锁 ======================

    /// <summary>
    /// 播放广告解锁格子
    /// </summary>
    public void WatchAds()
    {
        AudioManager.instance.clickSound.Play();

        // 根据当前广告类型播放对应广告
        if (AdsControl.Instance.currentAdsType == ADS_TYPE.ADMOB)
        {
            if (AdsControl.Instance.rewardedAd != null)
            {
                if (AdsControl.Instance.rewardedAd.CanShowAd())
                {
                    AdsControl.Instance.ShowRewardAd(EarnReward);
                }
            }
        }
        else if (AdsControl.Instance.currentAdsType == ADS_TYPE.UNITY)
        {
            ShowRWUnityAds();
        }
        else if (AdsControl.Instance.currentAdsType == ADS_TYPE.MEDIATION)
        {
            if (AdsControl.Instance.rewardedAd.CanShowAd())
                AdsControl.Instance.ShowRewardAd(EarnReward);
            else
                ShowRWUnityAds();
        }
    }

    /// <summary>
    /// 广告奖励发放：解锁当前格子
    /// </summary>
    public void EarnReward(Reward reward)
    {
        AudioManager.instance.rewardDone.Play();
        isLock = false;
        meshRenderer.material = cellMaterial;
        lockObj.SetActive(false);
    }

    /// <summary>
    /// 播放Unity广告解锁
    /// </summary>
    public void ShowRWUnityAds()
    {
        AdsControl.Instance.PlayUnityVideoAd((string ID, UnityAdsShowCompletionState callBackState) =>
        {
            // 广告播放完成 → 解锁
            if (ID.Equals(AdsControl.Instance.adUnityRWUnitId) && callBackState.Equals(UnityAdsShowCompletionState.COMPLETED))
            {
                isLock = false;
                meshRenderer.material = cellMaterial;
                lockObj.SetActive(false);
            }

            // 广告完成后重新加载广告
            if (ID.Equals(AdsControl.Instance.adUnityRWUnitId) && callBackState.Equals(UnityAdsShowCompletionState.COMPLETED))
            {
                AdsControl.Instance.LoadUnityAd();
            }

        });
    }

    #endregion
}