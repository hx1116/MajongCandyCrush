using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// 生命值管理器，负责体力值存储、恢复、消耗、无限生命计时
public class LivesManager : MonoBehaviour
{
    #region Constants
    /// <summary>
    /// Key to save the maximum number of lives for the player.
    /// </summary>
    private const string MAX_LIVES_SAVEKEY = "MaxLives";
    /// <summary>
    /// Key to save the number of currently available lives in the player preferences file.
    /// </summary>
    private const string LIVES_SAVEKEY = "Lives";
    /// <summary>
    /// Key to save the recovery start time in the player preferences file.
    /// </summary>
    private const string RECOVERY_TIME_SAVEKEY = "LivesRecoveryTime";
    /// <summary>
    /// Key to save the starting time of infinite lives.
    /// </summary>
    private const string INFINITE_LIVES_TIME_SAVEKEY = "InfiniteLivesStartTime";
    /// <summary>
    /// Key to save the total minutes of infinite lives given to the player.
    /// </summary>
    private const string INFINITE_LIVES_MINUTES_SAVEKEY = "InfiniteLivesMinutes";
    #endregion

    private double remainingSecondsWithInfiniteLives; // 无限生命剩余秒数

    public int MaxLives { get; private set; } // 最大生命值

    public int DefaultMaxLives = 5; // 默认最大生命值

    private DateTime infiniteLivesStartTime; // 无限生命开始时间

    private int infiniteLivesMinutes; // 无限生命总时长

    [HideInInspector]
    public int lives; // 当前生命值

    private DateTime recoveryStartTime; // 生命恢复开始时间

    // 是否拥有无限生命
    public bool HasInfiniteLives { get { return remainingSecondsWithInfiniteLives > 0D; } }

    private double secondsToNextLife; // 下一点生命恢复倒计时

    public UnityEvent OnRecoveryTimeChanged; // 恢复时间改变事件

    public UnityEvent OnLivesChanged; // 生命值改变事件

    private bool calculateSteps; // 是否开始计时

    // 是否生命值已满
    public bool HasMaxLives { get { return (lives >= MaxLives); } }

    public double MinutesToRecover = 30D; // 恢复一点生命所需分钟

    // 生命显示文字（无限则显示 ∞）
    public string LivesText { get { return HasInfiniteLives ? "∞" : lives.ToString(); } }

    public string CustomFullLivesText = "Full"; // 生命值满时显示文字

    public bool SimpleHourFormat = false; // 是否使用简化时间格式

    private bool applicationWasPaused; // 应用是否被暂停

    private void Awake()
    {
        //ResetPlayerPrefs();
        RetrievePlayerPrefs(); // 读取存档
    }

    // Start is called before the first frame update
    void Start()
    {
        InitTimer(); // 初始化计时器
    }

    // Update is called once per frame
    void Update()
    {
        if (calculateSteps)
        {
            StepRecoveryTime(); // 每帧更新倒计时
        }
    }

    // 应用暂停/恢复时处理
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            applicationWasPaused = true;
            calculateSteps = false;
        }
        else if (applicationWasPaused)
        {
            applicationWasPaused = false;
            InitTimer();
        }
    }

    // 读取玩家生命数据
    private void RetrievePlayerPrefs()
    {
        remainingSecondsWithInfiniteLives = 0D;
        MaxLives = PlayerPrefs.HasKey(MAX_LIVES_SAVEKEY) ? PlayerPrefs.GetInt(MAX_LIVES_SAVEKEY) : DefaultMaxLives;

        if (PlayerPrefs.HasKey(INFINITE_LIVES_TIME_SAVEKEY) && PlayerPrefs.HasKey(INFINITE_LIVES_MINUTES_SAVEKEY))
        {
            infiniteLivesStartTime = new DateTime(long.Parse(PlayerPrefs.GetString(INFINITE_LIVES_TIME_SAVEKEY)));
            infiniteLivesMinutes = PlayerPrefs.GetInt(INFINITE_LIVES_MINUTES_SAVEKEY);
        }
        else
        {
            infiniteLivesStartTime = DateTime.MinValue;
            infiniteLivesMinutes = 0;
        }

        if (PlayerPrefs.HasKey(LIVES_SAVEKEY) && PlayerPrefs.HasKey(RECOVERY_TIME_SAVEKEY))
        {
            lives = PlayerPrefs.GetInt(LIVES_SAVEKEY);
            recoveryStartTime = new DateTime(long.Parse(PlayerPrefs.GetString(RECOVERY_TIME_SAVEKEY)));
        }
        else
        {
            lives = MaxLives;
            recoveryStartTime = DateTime.Now;
        }

        if (lives > MaxLives)
        {
            FillLives();
        }
    }

    // 清空恢复倒计时
    private void SetSecondsToNextLifeToZero()
    {
        secondsToNextLife = 0;
        NotifyRecoveryTimeChanged();
    }

    // 通知所有事件更新
    private void NotifyAll()
    {
        NotifyRecoveryTimeChanged();
        NotifyLivesChanged();
    }

    // 通知恢复时间已变化
    private void NotifyRecoveryTimeChanged()
    {
        OnRecoveryTimeChanged.Invoke();
    }

    // 通知生命数量已变化
    private void NotifyLivesChanged()
    {
        OnLivesChanged.Invoke();
    }

    // 每帧更新恢复逻辑
    private void StepRecoveryTime()
    {
        if (HasInfiniteLives)
        {
            remainingSecondsWithInfiniteLives -= Time.deltaTime;
            if (remainingSecondsWithInfiniteLives < 0D)
            {
                remainingSecondsWithInfiniteLives = 0D;
                infiniteLivesMinutes = 0;
                infiniteLivesStartTime = new DateTime(0);
                NotifyLivesChanged();
            }
            NotifyRecoveryTimeChanged();
        }
        else if (!HasMaxLives)
        {
            if (secondsToNextLife > 0D)
            {
                secondsToNextLife -= Time.deltaTime;
                NotifyRecoveryTimeChanged();
            }
            else
            {
                GiveOneLife();
                NotifyLivesChanged();
                if (HasMaxLives)
                {
                    SetSecondsToNextLifeToZero();
                }
                else
                {
                    ResetSecondsToNextLife();
                }
            }
        }
    }

    // 重置下一点生命的恢复时间
    private void ResetSecondsToNextLife()
    {
        secondsToNextLife = MinutesToRecover * 60;
        NotifyRecoveryTimeChanged();
    }

    // 初始化计时器
    private void InitTimer()
    {
        remainingSecondsWithInfiniteLives = CalculateRemainingInfiniteLivesTime().TotalSeconds;
        if (!HasInfiniteLives)
        {
            secondsToNextLife = CalculateLifeRecovery().TotalSeconds;
        }
        calculateSteps = true;
        NotifyAll();
    }

    // 消耗一点生命
    public bool ConsumeLife()
    {
        if (HasInfiniteLives)
        {
            return true;
        }
        bool result;
        if (lives > 0)
        {
            result = true;

            // 如果生命是满的，开始计时恢复
            if (HasMaxLives)
            {
                recoveryStartTime = DateTime.Now;
                ResetSecondsToNextLife();
            }
            lives--;
            NotifyLivesChanged();
            SavePlayerPrefs();
           
        }
        else
        {
            result = false;
        }
        return result;
    }

    // 增加一点生命
    public void GiveOneLife()
    {
        if (!HasMaxLives && !HasInfiniteLives)
        {
            lives++;
            recoveryStartTime = DateTime.Now;
            SavePlayerPrefs();
            NotifyAll();
        }
    }

    // 填满所有生命
    public void FillLives()
    {
        if (!HasInfiniteLives)
        {
            lives = MaxLives;
            SetSecondsToNextLifeToZero();
            NotifyAll();
        }
    }

    // 增加最大生命上限
    public void AddLifeSlots(int quantity, bool fillLives = false)
    {
        if (HasMaxLives && !HasInfiniteLives)
        {
            recoveryStartTime = DateTime.Now;
            ResetSecondsToNextLife();
        }
        MaxLives += quantity;
        if (fillLives)
        {
            FillLives();
        }
        else
        {
            SavePlayerPrefs();
        }
        InitTimer();
    }

    // 给予无限生命
    public void GiveInifinite(int minutes)
    {
        if (minutes <= 0)
        {
            return;
        }
        if (!HasInfiniteLives)
        {
            FillLives();
            infiniteLivesStartTime = DateTime.Now;
        }
        infiniteLivesMinutes += minutes;
        remainingSecondsWithInfiniteLives += minutes * 60;
        NotifyAll();
    }

    // 保存数据到本地
    private void SavePlayerPrefs()
    {
        PlayerPrefs.SetInt(MAX_LIVES_SAVEKEY, MaxLives);
        PlayerPrefs.SetInt(LIVES_SAVEKEY, lives);
        PlayerPrefs.SetString(RECOVERY_TIME_SAVEKEY, recoveryStartTime.Ticks.ToString());
        PlayerPrefs.SetString(INFINITE_LIVES_TIME_SAVEKEY, infiniteLivesStartTime.Ticks.ToString());
        PlayerPrefs.SetInt(INFINITE_LIVES_MINUTES_SAVEKEY, infiniteLivesMinutes);
        try
        {
            PlayerPrefs.Save();
        }
        catch (Exception e)
        {
            Debug.LogError("Could not save LivesManager preferences: " + e.Message);
        }
    }

    // 重置生命数据
    public void ResetPlayerPrefs()
    {
        PlayerPrefs.DeleteKey(MAX_LIVES_SAVEKEY);
        PlayerPrefs.DeleteKey(RECOVERY_TIME_SAVEKEY);
        PlayerPrefs.DeleteKey(LIVES_SAVEKEY);
        PlayerPrefs.DeleteKey(INFINITE_LIVES_TIME_SAVEKEY);
        PlayerPrefs.DeleteKey(INFINITE_LIVES_MINUTES_SAVEKEY);
        RetrievePlayerPrefs();
    }

    // 计算剩余无限生命时间
    private TimeSpan CalculateRemainingInfiniteLivesTime()
    {
        DateTime now = DateTime.Now;
        TimeSpan elapsed = now - infiniteLivesStartTime;
        double minutesElapsed = elapsed.TotalMinutes;

        if (minutesElapsed < (double)infiniteLivesMinutes)
        {
            return TimeSpan.FromMinutes(infiniteLivesMinutes - minutesElapsed);
        }
        else
        {
            return TimeSpan.Zero;
        }
    }

    // 计算生命恢复时间
    private TimeSpan CalculateLifeRecovery()
    {
        DateTime now = DateTime.Now;
        TimeSpan elapsed = now - recoveryStartTime;
        double minutesElapsed = elapsed.TotalMinutes;

        while ((!HasMaxLives) && (minutesElapsed >= MinutesToRecover))
        {
            lives++;
            recoveryStartTime = DateTime.Now;
            minutesElapsed -= MinutesToRecover;
        }

        SavePlayerPrefs();

        if (HasMaxLives)
        {
            return TimeSpan.Zero;
        }
        else
        {
            return TimeSpan.FromMinutes(MinutesToRecover - minutesElapsed);
        }
    }

    // 获取剩余时间显示字符串
    public string RemainingTimeString
    {
        get
        {
            if (!HasInfiniteLives && HasMaxLives && !string.IsNullOrEmpty(CustomFullLivesText))
            {
                return CustomFullLivesText;
            }
            TimeSpan timerToShow = TimeSpan.FromSeconds(HasInfiniteLives ? remainingSecondsWithInfiniteLives : secondsToNextLife);
            if (timerToShow.TotalHours > 1D)
            {
                if (SimpleHourFormat)
                {
                    int hoursLeft = Mathf.RoundToInt((float)timerToShow.TotalHours);
                    return string.Format(">{0} hr{1}", hoursLeft, hoursLeft > 1 ? string.Empty : "");
                }
                return timerToShow.ToString().Substring(0, 8);
            }
            return timerToShow.ToString().Substring(3, 5);
        }
    }

    // 销毁时保存
    private void OnDestroy()
    {
        SavePlayerPrefs();
    }

}