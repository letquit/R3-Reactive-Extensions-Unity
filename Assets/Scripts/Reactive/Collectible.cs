using System;
using R3;
using R3.Triggers;      // 引入 R3 的触发器扩展包，提供 OnCollisionEnterAsObservable 等方法
using UnityEngine;

/// <summary>
/// 可拾取物控制器（如金币、血瓶等）
/// 
/// 核心逻辑：监听自身的物理碰撞事件，当发生碰撞时播放特效/音效并销毁自身。
/// </summary>
public class Collectible : MonoBehaviour
{
    [SerializeField] private ParticleSystem collectedVFX;   // 拾取时的粒子特效预制体
    [SerializeField] private AudioClip collectedSFX;        // 拾取时的音效片段

    private void Start()
    {
        // === 1. 将物理回调转换为响应式流 ===
        // this.OnCollisionEnterAsObservable(): 
        //   这是 R3.Triggers 提供的扩展方法。它在后台自动向 GameObject 注入一个隐藏的 
        //   Trigger 组件，并将 OnCollisionEnter 回调包装成 IObservable<Collision> 流。
        this.OnCollisionEnterAsObservable()
            
            // === 2. 订阅碰撞事件 ===
            .Subscribe(_ =>  
            {
                // ⚠️ 注意：这里的下划线 _ 代表 Collision 参数。
                // 如果你需要获取碰撞到的具体对象，可以写成 (collision) => 
                // 然后通过 collision.gameObject.CompareTag("Player") 进行判断
                
                // --- 执行拾取反馈 ---
                // 在当前位置生成粒子特效并立即播放
                Instantiate(collectedVFX, transform.position, Quaternion.identity).Play();
                
                // 在世界空间指定位置播放一次性音效（无需手动管理 AudioSource 生命周期）
                AudioSource.PlayClipAtPoint(collectedSFX, transform.position);
                
                // --- 销毁本体 ---
                Destroy(gameObject);
            })
            
            // === 3. 绑定生命周期 ===
            // .AddTo(this): 
            //   将这个订阅的生命周期绑定到当前的 GameObject。
            //   当这个物体被 Destroy 时，R3 会自动调用 Dispose() 取消订阅，
            //   防止对已销毁对象的引用导致内存泄漏或报错。
            .AddTo(this);
    }
}