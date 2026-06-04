using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// UI管理器，统一管理所有界面
public class UIManager : MonoBehaviour
{
    public GameView gameView; // 游戏主界面

    public PopupWin popupWin; // 胜利弹窗

    public PopupLose popupLose; // 失败弹窗

    public HomeView homeView; // 主页界面

    public CoinView coinView; // 金币显示界面

    public PopupSetting settingPopup; // 设置弹窗

    public PopupPiggyBank piggyBankPopup; // 存钱罐弹窗

    public PopupShop shopPopup; // 商店弹窗

    public PopupMoreCoin moreCoinPopup; // 更多金币弹窗

    public StartGoalPanel startGoalPanel; // 开始目标面板

    public PopupRefillLives fillLivesPopup; // 恢复生命弹窗

    public QuitGamePopup quitGamePopup; // 退出游戏弹窗

    public PopupQuest questPopup; // 任务弹窗

    public PopupQuestGiftReward questGiftReward; // 任务奖励弹窗

    // public PopupDaily dailyPopup; // 每日奖励弹窗

    public LuckyWheelView luckyWheelView; // 幸运转盘界面

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}