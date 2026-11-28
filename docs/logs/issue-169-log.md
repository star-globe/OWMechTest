---
Issue: #169 弾のモデルを作り直す（銃の口径に合わせる）
実装日: 2026-11-29
変更ファイル:
- tools/blender/weapon_parts.py（bullet_normal / bullet_heavy の定義を追加）
- blender/weapon.blend
- unity/Assets/Models/Weapons/Bullets/bullet_normal.fbx, bullet_heavy.fbx（新規）
- unity/Assets/Prefabs/Bullets/Normal/NormalBullet.prefab（見た目を bullet_normal に差し替え）
- unity/Assets/Prefabs/Bullets/Heavy/HeavyBullet.prefab（新規）
- unity/Assets/Prefabs/Bullets/Resources/BulletSettings/Bullet_003.asset（新規、bulletId 3）
- unity/Assets/Prefabs/Parts/Resources/GunSettings/Gun_003.asset（bulletId を 3 に）

実装方針:
- 弾を 2 種類にした。標準弾 bullet_normal（φ0.08×0.5 m、ライフル・短機関銃・ユニット用）と大口径弾 bullet_heavy（φ0.248×1.0 m、大口径砲用）
- モデルは weapon_parts.py の bullet_missile と同じ書き方で定義し、弾頭 Mat_Main・胴体 Mat_Sub・尾部の曳光 Mat_Light にした
- FBX のマテリアルは bullet_missile と同じく Prefabs/Parts/Materials/ に割り当て、アニメーションの読み込みは切った
- 当たり判定（Bullet の hitRadius、SphereCast）は人間の指示で、標準弾 0.1 のまま・大口径弾 0.2 にした
- 大口径弾のマスタは速度・攻撃力・寿命を Bullet_001 と同じにした（調整は別の Issue）
- 確認は Play 中に BulletManager.Fire で bulletId 1・3 を発射して行った（PR #253）

詰まった点・解決策:
- switch-to-unity.ps1 が 1 回目は「Blender が 30 秒以内に終了しない」で中断した。.blend は保存済みだったので、そのまま再実行して通った
- capture_game_view の save_path に unity/ClaudeTemp/ の絶対パスを指定しても Assets/ClaudeTemp/ に保存された。画像を unity/ClaudeTemp/ に移し、Assets/ClaudeTemp を削除した
- 新しい FBX はアニメーションの読み込みが有効（Generic）で取り込まれたので、ModelImporter で bullet_missile に合わせた

残課題・関連Issue:
- 大口径砲を装備した戦闘での発射は未確認
- 大口径弾の速度・攻撃力の調整
- NormalBullet / HeavyBullet にコンポーネントの無い空の子 Collider が残っている
- capture_game_view の保存先と CLAUDE.md の記述の食い違い（#66 に追加する候補）
- EN 弾の見た目は #133・#114 の後に別の Issue にする
---
