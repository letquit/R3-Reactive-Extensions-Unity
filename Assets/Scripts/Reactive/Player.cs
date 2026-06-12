using System;
using R3;                     // R3 核心库：提供 ReactiveProperty, Observable 等响应式原语
using R3.Triggers;            // R3 Triggers: 将 Unity 生命周期/物理回调桥接为 IObservable
using UnityEngine;

/// <summary>
/// 基于 R3 的响应式玩家控制器
/// 
/// 架构定位：
///   传统模式: TakeDamage() -> if(hp<=0) -> UI.Update() -> Animation.Play()
///   R3 模式:  CurrentHp.Subscribe() -> IsDead.Value = ... -> UI 自动绑定
///   
/// 核心优势：
///   1. 状态驱动而非事件驱动：HP 变化自动推导死亡状态，无需手动同步
///   2. 自动生命周期管理：AddTo(this) 确保对象销毁时取消订阅，防止内存泄漏
///   3. 物理事件流式化：OnCollisionEnterAsObservable 替代传统回调地狱
/// </summary>
public class Player : MonoBehaviour
{
    // === 传统 C# 事件（保留用于外部非响应式系统对接）===
    
    // ⚠️ 设计权衡：同时暴露 Action 事件和 ReactiveProperty 是常见的过渡策略
    // 允许旧系统继续 += OnPlayerDamaged，新系统使用 Subscribe(CurrentHp)
    public event Action<int> OnPlayerDamaged;

    // === 可序列化的响应式属性 ===
    
    // SerializableReactiveProperty: R3 提供的 Inspector 可视化版本
    // ✅ 可在编辑器中修改初始值并实时看到 UI/逻辑响应
    // ✅ 运行时序列化/反序列化保持响应性
    // 💡 常用于需要在编辑器调试的配置型状态（如分数、等级）
    public SerializableReactiveProperty<int> playerScore = new(0);

    // === 纯运行时配置 ===
    
    [SerializeField] private int maxHp = 150;
    
    // === 只读响应式属性 ===
    
    // Private Set + Public Get: 封装内部状态变更权
    // 外部只能通过 TakeDamage() 或 Heal() 修改 HP
    // 但可以自由 Subscribe 观察 HP 变化
    public ReactiveProperty<int> CurrentHp { get; private set; }
    
    // 派生状态：是否死亡
    // 由 CurrentHp 自动推导，外部不应直接设置
    public ReactiveProperty<bool> IsDead { get; private set; }

    private void Start()
    {
        // === 初始化响应式属性 ===
        CurrentHp = new ReactiveProperty<int>(maxHp);
        IsDead = new ReactiveProperty<bool>(false);

        // ============================================================
        // 管道 1: HP → 死亡状态推导
        // ============================================================
        // Subscribe: 订阅 CurrentHp 的变化
        // 每当 CurrentHp.Value 被赋值，lambda 自动执行
        // AddTo(this): 将订阅绑定到当前 GameObject 的生命周期
        //   → OnDestroy 时自动调用 Dispose()，无需手动取消
        CurrentHp.Subscribe(hp => IsDead.Value = hp <= 0).AddTo(this);

        // ============================================================
        // 管道 2: 碰撞事件 → 奖励处理
        // ============================================================
        this.OnCollisionEnterAsObservable()     // 桥接: OnCollisionEnter → IObservable<Collision>
            .Where(collision =>                 // 过滤: 只处理标记为 "Reward" 的对象
                collision.gameObject.CompareTag("Reward"))
            .Do(collision =>                    // 副作用: 日志输出（不改变数据流）
                Debug.Log("Collision detected with Reward!"))
            .Select(collision =>                // 投影: 从 Collision 提取接触点坐标
                collision.contacts[0].point)
            .Subscribe(collisionPoint =>        // 消费: 最终处理逻辑
            {
                Debug.Log($"Processed collision at point: {collisionPoint}");
                playerScore.Value += 10;        // 修改分数 → 触发 playerScore 的所有订阅者
            })
            .AddTo(this);                       // 生命周期绑定

        // ============================================================
        // 管道 3: 分数变化 → 日志/UI 更新
        // ============================================================
        // 独立订阅分数，解耦"加分逻辑"与"显示逻辑"
        // 即使没有碰撞，其他系统修改 playerScore 也会触发此日志
        playerScore.Subscribe(score => 
            Debug.Log($"Player Score: {score}"))
            .AddTo(this);
    }

    /// <summary>
    /// 受伤接口
    /// ⚠️ 注意：这里使用了命令式写法而非纯响应式
    /// 原因：伤害来源多样（子弹、陷阱、环境），不适合全部转为 Observable
    /// ReactiveProperty.Value 的 setter 本身就会触发所有订阅者
    /// </summary>
    public void TakeDamage(int damage)
    {
        // 1. 通知传统事件监听者（向后兼容）
        OnPlayerDamaged?.Invoke(damage);

        // 2. 更新响应式属性 → 自动触发 IsDead 推导 + UI 刷新
        // Mathf.Max(0, ...) 保证 HP 不会变为负数
        CurrentHp.Value = Mathf.Max(0, CurrentHp.Value - damage);
    }
}