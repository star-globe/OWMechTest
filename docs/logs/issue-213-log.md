---
Issue: #213 歩行時に下半身を移動方向、上半身をカメラ方向に向け、カニ歩き・後ろ歩きを切り替える
実装日: 2026-11-29
変更ファイル:
- unity/Assets/Script/Player/Movement/WalkGaitSelector.cs（新規。歩き方と下半身の向きの判定）
- unity/Assets/Tests/EditMode/WalkGaitSelectorTests.cs（新規）
- unity/Assets/Script/Parts/Frame/MechRig.cs（`SetMove` に移動方向を追加、`LateUpdate` で Hips / Spine を回す）
- unity/Assets/Script/Player/PlayerController.cs、PlayerPartsContainer.cs、UI/Customize/MechPreview.cs（`SetMove` の呼び出し）
- unity/Assets/Animations/Mech/MechAnimator.controller（`Gait` パラメーター、`WalkSide`・`WalkBack` のステート、歩行の速さ 0.18 → 0.12）
- docs/spec/プレイヤー操作.md（ちらつき防止の余裕と、下半身を回す速さを追記）
- PR #256

実装方針:
- 本体（Rigidbody）はもともとカメラの水平回転に合わせて回っているので、上半身はそのままでカメラを向く。下半身だけを回す
- 歩き方は、本体の正面から見た移動方向（速度）の角度で決める。80 度未満は前歩き、80〜100 度はカニ歩き、100 度以上は後ろ歩き。境界の前後 5 度は今の歩き方を保つ。下半身の目標の向きは、前歩きが移動方向、カニ歩きが正面、後ろ歩きが移動方向の反対。360 度/秒で近づける
- 判定は Unity に依存しない `WalkGaitSelector` に置いてテストを付け、`MechRig` から使う
- `MechRig.LateUpdate` で、Hips をワールドの上方向まわりに回し、Spine を逆に回す（Hips → Spine と Hips → 脚の親子関係を確かめた）。Animation Rigging は使っていない
- Animator は int の `Gait`（0 / 1 / 2）で `Walk`・`WalkSide`・`WalkBack` を切り替える。後ろ歩きはステートの速さを負にして `walk` を逆再生し、カニ歩きは仮に `walk` を使う
- カニ歩き・後ろ歩きの本番のクリップと、歩行の足幅を待機に合わせる作業は、Blender が必要なので #254（Design）に分けた（方針の段階で人間が承認）
- 旧来の `FootIK` / `FootHolder` / `FootRoot` は `IKTestScene` と `Under.prefab` だけで使われており、今の機体には関係しない

詰まった点・解決策:
- 下半身を回すと回転が 45 度ずつ積み重なった。全クリップが Hips / Spine の回転を持ち、Animator の更新モードも Normal だったが、姿勢を書かないフレームがあった。前回自分が書いた回転のままなら、前回の Animator の姿勢を基準に回すようにした（`MechRig.BoneYawOffset`）
- ボーンのローカルの前方向は横を向いていないので、向きの測定には使えなかった。左右の脚の付け根・左右の肩の位置の差で測った
- ミッション 3（Field_003）で確かめると、敵に撃破されて Result に飛んだ。アニメーションの確認は敵のいないミッション 1 で行う（人間の指示。ルールは別のマネジメント Issue で決める）
- Game ビューにフォーカスが無いと、`simulate_key` が機体の操作に届かなかった（Input System の `PointersAndKeyboardsRespectGameViewFocus`）。プレイヤーの制御を一時的に止め、`EditorApplication.update` から `MechRig.SetMove` に移動方向を直接渡して確かめた
- Battle へは `FieldManager.SetPendingMission` と `StateManager.GoToState(GameState.Battle)` で直接入った

残課題・関連Issue:
- #254: カニ歩き・後ろ歩きのクリップと、歩行の足幅を待機に合わせる（Design）
- 実際のキー操作での見た目と、斜面（Field_003）での動きは人間の確認待ち
- #214（ブースト移動時の傾き）は同じ `MechRig` を触る
---
