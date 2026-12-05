using UnityEngine;

namespace AdvancedGears
{
    /// <summary>
    /// ルックチェック用のプレイヤー機体（PlayerLookCheck.prefab）に付ける。
    /// MainScene を通らずに Play したシーンでも、固定の組み合わせのパーツを表示するだけの置物にする。
    /// - マスタを読み込む（パーツの組み立ては PlayerPartsContainer.Start が行う）
    /// - 操作・カメラ・被弾・撃破のコンポーネントを止める（PlayerManager.CreatePlayer での初期化と入力の管理を前提にしているため）
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class PlayerLookCheck : MonoBehaviour
    {
        private void Awake()
        {
            DebugBootstrap.EnsureInitialized();

            // Start より前に止めれば Start と Update は呼ばれない
            DisableAll<PlayerController>();
            DisableAll<FollowCamera>();
            DisableAll<CharacterHitReceiver>();
            DisableAll<CharacterDeadComponent>();
        }

        private void DisableAll<T>() where T : Behaviour
        {
            foreach (var component in GetComponentsInChildren<T>(true))
                component.enabled = false;
        }
    }
}
