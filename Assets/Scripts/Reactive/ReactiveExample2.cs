using System;
using System.Threading;
using Kamgam.UGUIParticles;     // UGUI 粒子特效插件
using R3;                       // R3 响应式编程核心库
using TMPro;                    // TextMeshPro 文本组件
using UnityEngine;
using UnityEngine.UI;           // Unity 原生 UI (Button)

/// <summary>
/// 响应式 UI 控制器示例
/// 
/// 核心职责：
///   1. 监听 Player 的状态变化（分数、HP、死亡），自动更新 UI
///   2. 监听 UI 按钮点击，触发 Player 逻辑
///   3. 统一管理所有订阅的生命周期，防止内存泄漏
/// </summary>
public class ReactiveExample2 : MonoBehaviour
{
    #region Public Fields

    [SerializeField] private ParticleImage particleImage;       // 受击/得分时的粒子特效
    [SerializeField] private TextMeshProUGUI counterText;       // 分数显示文本
    [SerializeField] private Button cancelButton;               // 用于触发取消令牌的测试按钮
    [SerializeField] private Button coinButton;                 // 模拟受伤/加分的交互按钮

    #endregion

    [SerializeField] private Player player;                     // 玩家数据源引用

    // ⚠️ 遗留字段：当前激活代码未使用这些变量，属于历史残留
    private IDisposable subScription;                           // 拼写错误：应为 subscription
    private CancellationTokenSource cts;                        // 手动管理的取消令牌
    private IDisposable disposable;                             // 组合后的统一销毁句柄

    private void Awake()
    {
        counterText.text = "0";                                 // 初始化 UI 默认值
        
        // 创建 CTS 并绑定到 cancelButton
        // 点击此按钮会触发 Cancel，可用于中断依赖该 token 的异步操作
        cts = new CancellationTokenSource();
        cancelButton.onClick.AddListener(() => cts.Cancel());
    }

    // ================================================================
    // 已注释的历史版本 Start / OnDestroy（教学对比区）
    // ================================================================
    
    // --- 版本 1: AddTo(this) ---
    // ✅ 最简洁：直接绑定到 GameObject 生命周期
    // ❌ 缺点：如果需要在运行时动态添加/移除订阅，AddTo(this) 无法单独撤销某一个
    
    // --- 版本 2: Disposable.Combine ---
    // ✅ 手动收集所有订阅到一个数组中
    // ❌ 缺点：每次新增订阅都要修改 Combine 的参数列表，容易遗漏
    
    // --- 版本 3: Disposable.CreateBuilder ---
    // ✅ 性能更好：Builder 模式避免多次分配
    // ❌ 缺点：Build() 之后变成不可变集合，仍不支持动态增删

    // ================================================================
    // 当前激活的实现：使用 DisposableBag
    // ================================================================
    
    // DisposableBag: R3 提供的轻量级结构体容器
    // ✅ 专为"运行时动态添加订阅"设计
    // ✅ 内部使用 List 或数组池，支持随时 Add 和 Clear
    // ✅ 作为 struct，避免了额外的类实例化开销
    private DisposableBag d;
    
    private void Start()
    {
        // === 管道 1: 分数 → UI 文本 ===
        // Where(value > 0): 过滤掉初始值 0，避免无意义的 UI 刷新
        // Subscribe: 将最新分数同步到 TMP 文本组件
        // AddTo(ref d): 将订阅句柄存入 DisposableBag（注意 ref 传递）
        player.playerScore.Where(value => value > 0)
            .Subscribe(_ =>
            {
                counterText.text = player.playerScore.Value.ToString();
                // particleImage.Play(); // 可选：得分时播放特效
            })
            .AddTo(ref d);
        
        // === 管道 2: 传统 Action 事件 → IObservable ===
        // Observable.FromEvent: 将 C# event (+=/-=) 桥接为响应式流
        // 参数 1: addHandler (如何注册)
        // 参数 2: removeHandler (如何注销) ← 极其重要！Dispose 时会自动调用
        Observable.FromEvent<int>(
            handler => player.OnPlayerDamaged += handler,
            handler => player.OnPlayerDamaged -= handler
        ).Subscribe(damage => Debug.Log($"Player took {damage} damage!"))
          .AddTo(ref d);
        
        // === 管道 3: HP 变化 → 日志 ===
        player.CurrentHp.Subscribe(x => Debug.Log("HP:" + x))
            .AddTo(ref d);
        
        // === 管道 4: 死亡状态 → 禁用按钮 ===
        // Where(isDead == true): 仅在变为 true 时触发，false→false 不触发
        // ⚠️ 优化建议：改用 DistinctUntilChanged() 更安全
        player.IsDead.Where(isDead => isDead == true)
            .Subscribe(_ => coinButton.enabled = false)
            .AddTo(ref d);
        
        // ⚠️ 不一致之处：coinButton 的订阅没有加入 DisposableBag！
        // 这意味着它不会被 d.Dispose() 清理
        // 虽然 Button.onClick.AsObservable() 内部可能做了处理，但最好保持一致
        subScription = coinButton.OnClickAsObservable().Subscribe(_ =>
        {
            player.TakeDamage(99);
            particleImage.Play();
        });
    }

    private void OnDestroy()
    {
        // 统一清理 DisposableBag 中的所有订阅
        d.Dispose();
        
        // 清理遗留的手动资源
        disposable?.Dispose();
        cts?.Dispose();
    }
}