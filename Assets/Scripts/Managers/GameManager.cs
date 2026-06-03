using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 游戏全局管理器（单例），控制游戏状态、数据存储、流程切换
public class GameManager : MonoBehaviour
{
    public static GameManager instance; // 单例实例

    public BoardController boardController; // 棋盘控制器

    public BoardGenerator boardGenerator; // 地图生成器

    public CellHolder cellHolder; // 手牌管理器

    public StandbyHolder standbyHolder; // 待命区管理器

    public CardSkinConfig cardSkinConfig; // 卡皮肤配置

    public RewardConfig rewardConfig; // 奖励配置

    public PoolManager poolManager; // 对象池

    public UIManager uiManager; // UI管理器

    public LivesManager livesManager; // 生命值管理器

    public ParticleSystem confetiVfx; // 胜利庆祝特效

    public ParticleSystem hammerExplosionVfx; // 锤子爆炸特效

    [HideInInspector]
    public int levelIndex; // 当前关卡

    public int levelTest; // 测试用关卡

    public bool isTestMode; // 是否开启测试模式

    public int coinValue; // 当前金币

    public int currentLuckyWheel; // 当前幸运转盘次数

    public int hammerBoosterValue; // 锤子道具数量

    public int moveBoosterValue; // 移动道具数量

    public int shuffleBoosterValue; // 洗牌道具数量

    // 游戏状态枚举
    public enum GAME_STATE
    {
        HOME,       // 主页
        READY,      // 准备开始
        PLAYING,    // 游戏中
        SHOW_POPUP, // 弹窗显示
        GAME_WIN,   // 胜利
        GAME_OVER   // 失败
    };

    public GAME_STATE currentGameState; // 当前游戏状态

    private void Awake()
    {
        instance = this; // 单例赋值
        Application.targetFrameRate = 60; // 锁定60帧
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // 加载游戏（入口）
    public void LoadGame()
    {
        LoadGameData();
        ShowHome();
    }

    // 读取本地存储数据（关卡、金币、道具）
    private void LoadGameData()
    {
        // 第一次进入游戏，初始化数据
        if (PlayerPrefs.GetInt("FirstGame") == 0)
        {
            levelIndex = 1;
            coinValue = 50;
            hammerBoosterValue = 1;
            moveBoosterValue = 1;
            shuffleBoosterValue = 1;
            currentLuckyWheel = 1;
            PlayerPrefs.SetInt("FirstGame", 1);
            PlayerPrefs.SetInt("Coin", coinValue);
            PlayerPrefs.SetInt("Hammer", hammerBoosterValue);
            PlayerPrefs.SetInt("Move", moveBoosterValue);
            PlayerPrefs.SetInt("Shuffle", shuffleBoosterValue);
            PlayerPrefs.SetInt("CurrentLevel", levelIndex);
            PlayerPrefs.SetInt("CurrentLuckyWheel", currentLuckyWheel);
        }
        else
        {
            // 读取已有存档
            coinValue = PlayerPrefs.GetInt("Coin");
            levelIndex = PlayerPrefs.GetInt("CurrentLevel");
            hammerBoosterValue = PlayerPrefs.GetInt("Hammer");
            moveBoosterValue = PlayerPrefs.GetInt("Move");
            shuffleBoosterValue = PlayerPrefs.GetInt("Shuffle");
            currentLuckyWheel = PlayerPrefs.GetInt("CurrentLuckyWheel");
        }

        // 测试模式直接使用测试关卡
        if (isTestMode)
            levelIndex = levelTest;
    }

    // 显示主页
    private void ShowHome()
    {
        currentGameState = GAME_STATE.HOME;
        poolManager.InitPool();
        uiManager.homeView.InitView();
        uiManager.homeView.ShowView();
        uiManager.coinView.InitView();
        uiManager.coinView.ShowView();
        uiManager.coinView.coinContent.gameObject.SetActive(true);
        uiManager.coinView.lifeContent.gameObject.SetActive(true);
    }

    // 初始化游戏
    private void InitGame()
    {
        currentGameState = GAME_STATE.READY;
        boardGenerator.InitBoardGenerator();
        standbyHolder.InitStandbyHolder();

        boardController.InitBoardController();
        uiManager.homeView.HideView();
        uiManager.coinView.ShowView();
        uiManager.coinView.coinContent.gameObject.SetActive(true);
        uiManager.coinView.lifeContent.gameObject.SetActive(false);
        uiManager.gameView.InitView();
        uiManager.gameView.ShowView();
        uiManager.startGoalPanel.InitView();
        uiManager.startGoalPanel.ShowView();
    }

    // 开始游戏
    public void PlayGame()
    {
        InitGame();
    }

    // Update is called once per frame
    void Update()
    {
        // 测试快捷键：增加金币
        if (Input.GetKeyDown(KeyCode.G))
        {
            AddCoin(1000);
        }

        // 测试快捷键：打开任务奖励
        if (Input.GetKeyDown(KeyCode.R))
        {
            uiManager.questGiftReward.SetModel(rewardConfig.rewardQuest3);
            uiManager.questGiftReward.InitView();
            uiManager.questGiftReward.ShowView();
        }
    }

    // 游戏胜利
    public void ShowGameWin()
    {
        currentGameState = GAME_STATE.GAME_WIN;
        AudioManager.instance.winSound.Play();
        cellHolder.ClearCellHolder();
        boardController.ClearBoard();
        boardController.RotateAnim();
        uiManager.gameView.HideView();
        confetiVfx.Play();
        StartCoroutine(ShowGameWinIE());
    }

    // 游戏失败
    public void ShowGameLose()
    {
        currentGameState = GAME_STATE.GAME_OVER;
        AudioManager.instance.winSound.Play();
        StartCoroutine(ShowGameLoseIE());
    }

    // 胜利协程：延迟显示胜利弹窗
    IEnumerator ShowGameWinIE()
    {
        yield return new WaitForSeconds(2.0f);
        uiManager.popupWin.InitView();
        uiManager.popupWin.ShowView();

        // 非测试模式才更新关卡
        if (!isTestMode)
        {
            levelIndex++;

            if (currentLuckyWheel < 5)
                currentLuckyWheel++;

            PlayerPrefs.SetInt("CurrentLuckyWheel", currentLuckyWheel);
            PlayerPrefs.SetInt("CurrentLevel", levelIndex);
        }

        // 任务进度更新
        uiManager.questPopup.IncreaseProgressQuest(0, 1);
        uiManager.questPopup.IncreaseProgressQuest(4, 1);
    }

    // 失败协程：延迟显示失败弹窗
    IEnumerator ShowGameLoseIE()
    {
        yield return new WaitForSeconds(1.0f);
        uiManager.popupLose.InitView();
        uiManager.popupLose.ShowView();
    }

    // 重新开始当前关卡
    public void Replay()
    {
        uiManager.popupWin.HideView();
        InitGame();
    }

    // 进入下一关
    public void NextLevel()
    {
        uiManager.popupWin.HideView();
        InitGame();
    }

    // 返回主页
    public void BackToHome()
    {
        currentGameState = GAME_STATE.HOME;
        cellHolder.ClearCellHolder();
        boardGenerator.ClearMap();
        // uiManager.gameView.DisableArrow();
        uiManager.gameView.HideView();
        uiManager.homeView.InitView();
        uiManager.homeView.ShowView();
        uiManager.coinView.InitView();
        uiManager.coinView.ShowView();
        uiManager.coinView.coinContent.gameObject.SetActive(true);
        uiManager.coinView.lifeContent.gameObject.SetActive(true);
    }

    // 增加金币
    public void AddCoin(int moreCoin)
    {
        StartCoroutine(AddCoinIE(moreCoin));
    }

    // 减少金币
    public void SubCoin(int subCoin)
    {
        coinValue -= subCoin;
        PlayerPrefs.SetInt("Coin", coinValue);
        uiManager.coinView.UpdateCoinTxt();
    }

    // 金币动画+数值增加协程
    IEnumerator AddCoinIE(int moreCoin)
    {
        AudioManager.instance.coinFlySound.Play();
        uiManager.coinView.SpawnCoin(Vector3.zero - new Vector3(0.0f, 10.0f, 0.0f));
        yield return new WaitForSeconds(0.75f);
        AudioManager.instance.coinFlySound.Stop();
        AudioManager.instance.coinCollectSound.Play();
        coinValue += moreCoin;
        PlayerPrefs.SetInt("Coin", coinValue);
        uiManager.questPopup.IncreaseProgressQuest(1, moreCoin);
        uiManager.questPopup.IncreaseProgressQuest(3, moreCoin);
        uiManager.coinView.UpdateCoinTxt();
    }

    // 增加锤子道具
    public void AddHammerBooster(int moreValue)
    {
        hammerBoosterValue += moreValue;
        PlayerPrefs.SetInt("Hammer", hammerBoosterValue);
    }

    // 增加移动道具
    public void AddMoveBooster(int moreValue)
    {
        moveBoosterValue += moreValue;
        PlayerPrefs.SetInt("Move", moveBoosterValue);
    }

    // 增加洗牌道具
    public void AddShuffleBooster(int moreValue)
    {
        shuffleBoosterValue += moreValue;
        PlayerPrefs.SetInt("Shuffle", shuffleBoosterValue);
    }
}