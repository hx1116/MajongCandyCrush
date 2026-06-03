using System;
using UnityEngine;
using UnityEngine.Purchasing;

// 应用内支付管理器（IAP），处理商品购买、价格获取、订单回调
public class IAPManager : MonoBehaviour, IStoreListener
{
    public static IAPManager instance; // 单例
    private static IStoreController m_StoreController; // 支付系统控制器
    private static IExtensionProvider m_StoreExtensionProvider; // 商店扩展

    // 通用商品ID（仅示例）
    public static string kProductIDConsumable = "consumable";
    public static string kProductIDNonConsumable = "nonconsumable";
    public static string kProductIDSubscription = "subscription";

    // 苹果商店订阅ID
    private static string kProductNameAppleSubscription = "com.unity3d.subscription.new";

    // 谷歌商店订阅ID
    private static string kProductNameGooglePlaySubscription = "com.unity3d.subscription.original";

    // 支付回调状态
    public enum IAP_CALLBACK_STATE
    {
        SUCCESS, // 成功
        FAIL     // 失败
    }

    // 支付回调委托
    private Action<string, IAP_CALLBACK_STATE> PurchaserManager_Callback = delegate (string _iapID, IAP_CALLBACK_STATE _callBackState) { };
    public static Action InitializeSucceeded; // 初始化成功事件
    public static event Action RestoreCompleted; // 恢复购买完成
    public static event Action RestoreFailed;    // 恢复购买失败

    private void Awake()
    {
        instance = this;
        DontDestroyOnLoad(this); // 跨场景不销毁
    }

    // Start is called before the first frame update
    void Start()
    {
        // 未初始化则开始初始化
        if (m_StoreController == null)
        {
            InitializePurchasing();
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    // 初始化支付系统
    public void InitializePurchasing()
    {
        if (IsInitialized())
        {
            return;
        }

        // 创建配置
        var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

        // 遍历所有IAP商品并添加
        foreach (string iapID in Enum.GetNames(typeof(Config.IAPPackageID)))
        {
            builder.AddProduct(iapID, ProductType.Consumable);
        }

        // 初始化支付
        UnityPurchasing.Initialize(this, builder);
    }

    // 判断是否已初始化
    public bool IsInitialized()
    {
        return m_StoreController != null && m_StoreExtensionProvider != null;
    }

    // 购买消耗品（金币/道具等）
    public void BuyConsumable(Config.IAPPackageID iapID, Action<string, IAP_CALLBACK_STATE> _purchaserManager_Callback)
    {
        PurchaserManager_Callback = _purchaserManager_Callback;
        BuyProductID(iapID.ToString());
    }

    // 购买非消耗品（去广告等）
    public void BuyNonConsumable(Config.IAPPackageID iapID, Action<string, IAP_CALLBACK_STATE> _purchaserManager_Callback)
    {
        PurchaserManager_Callback = _purchaserManager_Callback;
        BuyProductID(iapID.ToString());
    }

    // 购买非消耗品（示例）
    public void BuyNonConsumable()
    {
        BuyProductID(kProductIDNonConsumable);
    }

    // 购买订阅（示例）
    public void BuySubscription()
    {
        BuyProductID(kProductIDSubscription);
    }

    // 执行购买逻辑
    void BuyProductID(string productId)
    {
        if (IsInitialized())
        {
            Product product = m_StoreController.products.WithID(productId);

            if (product != null && product.availableToPurchase)
            {
                Debug.Log(string.Format("Purchasing product asychronously: '{0}'", product.definition.id));
                m_StoreController.InitiatePurchase(product);
            }
            else
            {
                Debug.Log("BuyProductID: FAIL. Not purchasing product, either is not found or is not available for purchase");
            }
        }
        else
        {
            Debug.Log("BuyProductID FAIL. Not initialized.");
            PurchaserManager_Callback.Invoke(productId, IAP_CALLBACK_STATE.FAIL);
        }
    }

    // 恢复购买（仅iOS）
    public void RestorePurchases()
    {
        if (!IsInitialized())
        {
            Debug.Log("RestorePurchases FAIL. Not initialized.");
            return;
        }

        // 苹果设备才需要恢复
        if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.OSXPlayer)
        {
            Debug.Log("RestorePurchases started ...");

            var apple = m_StoreExtensionProvider.GetExtension<IAppleExtensions>();
            apple.RestoreTransactions((result) => {
                Debug.Log("RestorePurchases continuing: " + result + ". If no further messages, no purchases available to restore.");
            });
        }
        else
        {
            Debug.Log("RestorePurchases FAIL. Not supported on this platform. Current = " + Application.platform);
        }
    }

    // 初始化成功
    public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
    {
        Debug.Log("OnInitialized: PASS");
        m_StoreController = controller;
        m_StoreExtensionProvider = extensions;
    }

    // 初始化失败
    public void OnInitializeFailed(InitializationFailureReason error)
    {
        throw new NotImplementedException();
    }

    public void OnInitializeFailed(InitializationFailureReason error, string message)
    {
        throw new NotImplementedException();
    }

    // 购买失败回调
    public void OnPurchaseFailed(UnityEngine.Purchasing.Product product, PurchaseFailureReason failureReason)
    {
        Debug.Log(string.Format("OnPurchaseFailed: FAIL. Product: '{0}', PurchaseFailureReason: {1}", product.definition.storeSpecificId, failureReason));
        PurchaserManager_Callback.Invoke(product.definition.id, IAP_CALLBACK_STATE.FAIL);
    }

    // 购买成功处理
    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        bool validPurchase = true;

        if (validPurchase)
        {
            // 购买成功，触发回调
            PurchaserManager_Callback.Invoke(args.purchasedProduct.definition.id, IAP_CALLBACK_STATE.SUCCESS);
            Debug.Log(string.Format("ProcessPurchase: PASS. Product: '{0}'", args.purchasedProduct.definition.id));
        }
        else
        {
            PurchaserManager_Callback.Invoke(args.purchasedProduct.definition.id, IAP_CALLBACK_STATE.FAIL);
        }

        return PurchaseProcessingResult.Complete;
    }

    // 获取本地货币价格（如 $0.99）
    public string GetLocalizedPriceString(string iapID)
    {
#if UNITY_EDITOR
        return "0.01$";
#endif
        var product = m_StoreController.products.WithID(iapID);
        if (product != null)
        {
            return product.metadata.localizedPriceString;
        }
        else
        {
            return "0.01$";
        }
    }
}