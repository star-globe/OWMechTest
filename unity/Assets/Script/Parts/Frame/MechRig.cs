using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

namespace AdvancedGears
{
    /// <summary>
    /// 機体の基準リグ。共通スケルトンと Animator を持ち、装着したパーツのメッシュを自分のボーンで動かす。
    /// Animator のパラメーター（移動速度・接地・腕の構え）もここで設定する。
    /// アニメーションがこのオブジェクト自身（アーマチュアのノード）の位置・回転も上書きするので、
    /// 機体への配置は親のオブジェクトで行う
    /// </summary>
    public class MechRig : MonoBehaviour
    {
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        static readonly int AimRightHash = Animator.StringToHash("AimRight");
        static readonly int AimLeftHash = Animator.StringToHash("AimLeft");
        static readonly int GaitHash = Animator.StringToHash("Gait");

        /// <summary>歩行とみなす水平方向の速さ（m/s）。Animator の Idle → Walk の遷移の条件と揃える</summary>
        const float WalkSpeedMin = 0.5f;

        /// <summary>下半身として回すボーン。脚はこの子にある</summary>
        const string LowerBodyBone = "Hips";
        /// <summary>上半身の根元のボーン。下半身の回転を打ち消してカメラの方向に戻す</summary>
        const string UpperBodyBone = "Spine";

        [SerializeField]
        Animator animator = null;

        [SerializeField]
        Transform skeletonRoot = null;

        [SerializeField]
        Transform partsRoot = null;

        [SerializeField, Tooltip("射撃してから腕の構えを保つ秒数")]
        float aimHoldTime = 1.0f;

        Dictionary<string, Transform> bones = null;
        readonly Dictionary<PartsAttachType, GameObject> attached = new Dictionary<PartsAttachType, GameObject>();

        AimHoldTimer rightAim;
        AimHoldTimer leftAim;

        readonly WalkGaitSelector gaitSelector = new WalkGaitSelector();
        Transform lowerBody;
        Transform upperBody;
        BoneYawOffset lowerBodyYaw;
        BoneYawOffset upperBodyYaw;

        private void Awake()
        {
            Assert.IsNotNull(animator);
            Assert.IsNotNull(skeletonRoot);
            Assert.IsNotNull(partsRoot);

            rightAim = new AimHoldTimer(aimHoldTime);
            leftAim = new AimHoldTimer(aimHoldTime);

            Bones.TryGetValue(LowerBodyBone, out lowerBody);
            Bones.TryGetValue(UpperBodyBone, out upperBody);
            if (lowerBody == null || upperBody == null)
                Debug.LogErrorFormat(this, "[MechRig] 下半身を回すボーン {0} / {1} が基準リグにありません", LowerBodyBone, UpperBodyBone);
        }

        private void Update()
        {
            var delta = Time.deltaTime;
            rightAim.Tick(delta);
            leftAim.Tick(delta);

            animator.SetBool(AimRightHash, rightAim.IsActive);
            animator.SetBool(AimLeftHash, leftAim.IsActive);
        }

        /// <summary>
        /// Animator が姿勢を決めた後に、下半身を移動方向へ回し、上半身はその分を戻して本体の正面（カメラの方向）に保つ
        /// </summary>
        private void LateUpdate()
        {
            if (lowerBody == null || upperBody == null)
                return;

            var yaw = gaitSelector.LowerBodyYaw;
            // 上半身は下半身の子なので、下半身を回してから戻す
            lowerBodyYaw.Apply(lowerBody, yaw);
            upperBodyYaw.Apply(upperBody, -yaw);
        }

        /// <summary>
        /// ボーンを Animator の姿勢からワールドの上方向まわりに回す。
        /// Animator が姿勢を書かないフレームがある（ボーンが前のフレームに回したままになる）ため、
        /// 前回回した値のままなら、前回の Animator の姿勢を基準にして回転が積み重ならないようにする
        /// </summary>
        struct BoneYawOffset
        {
            Quaternion animatedLocal;
            Quaternion appliedLocal;
            bool hasApplied;

            public void Apply(Transform bone, float yaw)
            {
                var current = bone.localRotation;
                if (!hasApplied || current != appliedLocal)
                    animatedLocal = current;

                bone.localRotation = animatedLocal;
                bone.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * bone.rotation;

                appliedLocal = bone.localRotation;
                hasApplied = true;
            }
        }

        Dictionary<string, Transform> Bones
        {
            get
            {
                if (bones == null)
                {
                    var duplicates = new List<string>();
                    var pairs = new List<KeyValuePair<string, Transform>>();
                    foreach (var t in skeletonRoot.GetComponentsInChildren<Transform>(true))
                        pairs.Add(new KeyValuePair<string, Transform>(t.name, t));

                    bones = MechBoneMap.BuildDictionary(pairs, duplicates);
                    if (duplicates.Count > 0)
                        Debug.LogWarningFormat("[MechRig] ボーン名が重複しています: {0}", string.Join(", ", duplicates));
                }
                return bones;
            }
        }

        /// <summary>スロットのパーツを差し替える。part が null ならスロットを空にする</summary>
        public void Attach(PartsAttachType slot, MechFramePart part)
        {
            if (attached.TryGetValue(slot, out var old) && old != null)
                Destroy(old);
            attached.Remove(slot);

            if (part == null)
                return;

            // ボーン名（Head など）と紛らわしくならないよう接頭辞を付ける
            var container = new GameObject("Part_" + slot);
            container.transform.SetParent(partsRoot, false);

            var missing = new List<string>();
            foreach (var renderer in part.GetRenderers())
            {
                var names = new string[renderer.bones.Length];
                for (int i = 0; i < names.Length; i++)
                    names[i] = renderer.bones[i] != null ? renderer.bones[i].name : null;

                var rootName = renderer.rootBone != null ? renderer.rootBone.name : null;

                renderer.bones = MechBoneMap.Remap(names, Bones, missing);
                renderer.rootBone = rootName != null && Bones.TryGetValue(rootName, out var root) ? root : skeletonRoot;
                renderer.transform.SetParent(container.transform, false);
            }

            if (missing.Count > 0)
                Debug.LogErrorFormat("[MechRig] {0} のボーンが基準リグにありません: {1}", part.name, string.Join(", ", missing));

            // メッシュを移したので、パーツ側に残ったスケルトンは不要
            Destroy(part.gameObject);
            attached[slot] = container;
        }

        /// <summary>
        /// 取り付け位置（ブースターなど）をボーンの子に付け替え、アニメーションに追従させる。
        /// すでにスケルトンの子なら何もしない。プレハブ上の配置は待機姿勢を基準にしているので、
        /// 現在の状態を評価してから見た目の位置を保ったまま付け替える
        /// </summary>
        public void FollowBone(Transform target, string boneName)
        {
            if (target == null || target.IsChildOf(skeletonRoot))
                return;

            if (!Bones.TryGetValue(boneName, out var bone))
            {
                Debug.LogErrorFormat(this, "[MechRig] {0} を付け替えるボーン {1} が基準リグにありません", target.name, boneName);
                return;
            }

            // 時間を進めずに現在の状態の姿勢をボーンに反映する
            animator.Update(0f);
            target.SetParent(bone, true);
        }

        /// <summary>
        /// 水平方向の移動速度と接地状態を Animator に渡し、歩き方と下半身の向きを決める。
        /// localMoveDirection は本体から見た水平方向の移動の向き（x: 右、y: 前）。毎フレーム呼ぶ
        /// </summary>
        public void SetMove(float horizontalSpeed, bool isGrounded, Vector2 localMoveDirection)
        {
            var isWalking = isGrounded && horizontalSpeed > WalkSpeedMin;
            var moveAngle = Mathf.Atan2(localMoveDirection.x, localMoveDirection.y) * Mathf.Rad2Deg;
            gaitSelector.Update(isWalking, moveAngle, Time.deltaTime);

            animator.SetFloat(SpeedHash, horizontalSpeed);
            animator.SetBool(IsGroundedHash, isGrounded);
            animator.SetInteger(GaitHash, (int)gaitSelector.Gait);
        }

        /// <summary>射撃したときに呼ぶ。しばらく腕を構える</summary>
        public void NotifyFire(bool isRight)
        {
            if (isRight)
                rightAim.Trigger();
            else
                leftAim.Trigger();
        }
    }
}
