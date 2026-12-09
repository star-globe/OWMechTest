---
Issue: #272 プレイヤー機体のモデルのプロポーションと全高を参考画像に合わせて調整する
実装日: 2026-12-10
変更ファイル:
- docs/spec/アートディレクション.md（「人型兵器のプロポーション」と「シルエット」の寸法表）
- tools/blender/mech_frame_parts.py（関節基準に書き直し。apply_rig_joints() を追加）
- blender/mech_frame.blend（rig_mech のボーン、全 18 パーツ、idle）
- unity/Assets/Models/Rig/rig_mech.fbx、unity/Assets/Models/Parts/**（全パーツの FBX）
- unity/Assets/Prefabs/Mech/MechBody.prefab、unity/Assets/Resources/PlayerSettings/PlayerNPC.prefab（ブースターの取り付け位置）
- docs/blender-unity-pipeline.md（関節の位置の説明）
- PR: #275

実装方針:
- 全高は 8 m のまま（待機姿勢の頭頂 8.02 m）、体のバランスだけを参考画像（first_concept）に合わせた。参考画像を計測した寸法を仕様書の「シルエット」に表としてまとめた
- 関節の位置を mech_frame_parts.py の定数にまとめ、ボーン（apply_rig_joints()）と箱の座標の両方をそこから決めるようにした。腕の軸 ±1.3 m → ±2.65 m、股関節 ±0.55 m → ±1.2 m。脚は足首に向かって少し外へ開き、待機姿勢で足の間隔が ±1.85 m になる
- 待機姿勢では腰が約 0.18 m 下がるので、休止姿勢の胴体を 0.1 m 上げて、待機姿勢で寸法の目安に合わせた
- idle は build_idle() で作り直した。walk / aim_right / aim_left はそのまま使えることを数値で確かめた
- light / heavy も同じ関節を共有し、肩アーマーとすねの大きさで差をつけた（待機姿勢の横幅 light 7.1 m / standard 7.4 m / heavy 8.1 m）。差が小さく収まったので、Issue を分けずに 1 つの PR で行った
- ブースターの取り付け位置を新しい胴体の外へ動かした（後ろ・前 ±0.75 m → ±1.1 m、横 ±0.95 m → ±1.6 m）
- 確認: コンパイルエラー 0、EditMode テスト 337 件 green、カスタマイズ画面での組み立て、ミッション 1 での歩行・ブースト・射撃。人間がローカルマシンで目視でも確認した

詰まった点・解決策:
- Blender MCP が起動しなかった: Windows 11 のスマート アプリ コントロールが blender-mcp.exe を止めていた（os error 4551）。人間が設定を直して解消した
- セッションを作り直した: 最初のセッションは Blender MCP がつながらず中断した（Remote Control のセッションでは /mcp で再接続できない）。新しいセッションの開始時にも人間が Blender を一度閉じていたため、Blender の起動と localhost:9876 の応答を人間が確かめてから再開した。また、SessionStart フックが Blender の未起動を見て Unity を自動で起動していた
- Play 前のシーン確認が漏れた: プレハブ（MechBody / PlayerNPC）を保存したあと、確認し直さずにメニューから Play した。シーン内のプレハブインスタンスに変更が反映されて Customize シーンが dirty になっており、「Scene(s) Have Been Modified」のダイアログで Editor が止まった。人間が Don't Save を選んで解消した。プレハブの保存のあとも、Play の直前に毎回 list_open_scenes で確かめる
- 拳の下端が目安（3.55 m）より低い（3.41 m）。待機姿勢の八の字の角度は変えない決定なので、目安との差として残した

残課題・関連Issue:
- 三人称カメラの照準と機体の重なり: standard で、画面中央（照準）と機体の左端の間が画面幅の 1% しかない。heavy では肩アーマーが照準にかかるおそれがある。カメラの位置の調整を別の Issue にすることを推奨
- 当たり判定（カプセルの半径 1.4 m）と NavMesh のエージェント（半径 1.4 m）は変えていない。見た目の横幅は 7.4 m あるので、狭い通路や壁際では肩が壁にめり込んで見える
- #254（カニ歩き・歩行の足幅）は、この変更の足幅（±1.85 m）を前提に進める
---
