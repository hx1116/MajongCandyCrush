
using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;
using System;
namespace Game.Hotfix
{
    public class DailyForm : UGuiForm
    {
        private long mLastUnitTime;

        private int mLastSecondInDay;

        private const int SECONDS_PER_DAY = 24 * 60 * 60;


        [SerializeField]
        private Button m_CloseButton = null;

        [SerializeField]
        private Button m_GetRewardButton = null;

        [SerializeField]
        private DailyItem[] dailyViewArr;


        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            // 打开界面时可在这里初始化数据
            RefreshDailyRewardState();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            base.OnClose(isShutdown, userData);
        }

        // ======================= 按钮点击事件 =======================
        public void OnCloseButtonClick()
        {
            Log.Info("关闭界面");

            Game.GameEntry.UI.CloseUIForm(this);

        }

        public void OnGetRewardButtonClick()
        {
            // 领取每日奖励逻辑
            ReceiveDailyReward();
        }

        public void CheckNewDay()
        {
            long timeStamp = (long)DateTime.UtcNow.Subtract(new DateTime(2019, 1, 1)).TotalSeconds;
            int currentSecondInDay = (int)(DateTime.Now - DateTime.Today).TotalSeconds;

            if (currentSecondInDay == (mLastUnitTime + SECONDS_PER_DAY))
            {
                mLastUnitTime = timeStamp;
                mLastSecondInDay = currentSecondInDay;

                //mClaimed.setValue(false);
                //mClaimGoldCoundInDay.setValue(0);
            }
        }
        private void RefreshDailyRewardState()
        {
            long dailyKey = (long)DateTime.Today.Subtract(new DateTime(2019, 1, 1)).TotalSeconds;

            for (int i = 0; i < dailyViewArr.Length; i++)
            {
                dailyViewArr[i].itemIndex = i;
                dailyViewArr[i].InitItem();
                if (PlayerPrefs.GetInt("Daily" + dailyKey.ToString() + i.ToString()) == 0)
                {
                    dailyViewArr[i].EnableItem();
                }
                else
                {
                    dailyViewArr[i].DisableItem();
                }
            }
        }

        private void ReceiveDailyReward()
        {
            // 执行领取奖励逻辑
            Log.Info("领取每日奖励成功");

            // 领取后关闭界面
            Close();
        }
    }
}