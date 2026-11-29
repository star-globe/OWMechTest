# 許可確認（承認画面）の調査

Claude Code の作業中に出る承認画面を減らすため、手元のセッション記録から「どの呼び出しで承認画面が出たか」を集計し、改修の案をまとめる。2 台の作業マシンの結果がそろったら、改修用のセッションを新しく作って進める。

関連: PR #146（つないだ git コマンドを拒否するフック、許可リストの追加、作業ルールの見直し）

## 進捗

| マシン | 集計日 | 対象 | 状態 |
|---|---|---|---|
| Logic マシン（PR #146 の検証をしたマシン。旧称マシン A） | 2026-11-15 | 16 セッション（2026-11-08 以降） | 集計済み |
| Design マシン（旧称マシン B） | 2026-11-15 | 29 セッション（2026-11-10 以降） | 集計済み |
| 改修 | 2026-11-15 | プロジェクトの設定・フック・ルール | PR #150 でマージ済み（「改修の内容」）。2 台とも片付けが済んだ（Design マシンは PR #150 の動作確認も済み） |
| 週次（Logic） | 2026-11-29 | 16 セッション（2026-11-16 以降） | 集計済み |
| 週次（Design） | 2026-11-29 | 12 セッション（2026-11-24 以降） | 集計済み |
| 2 回目の改修 | 2026-11-29 | 2026-11-29 の週次の集計の改修の候補 | PR を作成（「2 回目の改修（2026-11-29）」）。未検証（クラウドで作成したため。フックと集計スクリプトは各マシンで確かめる） |

## 集計の手順

PowerShell 7 で、リポジトリのルートから次を実行する。読み取りだけで、何も書き換えない。

PowerShell 7 は通常版（`winget install --id Microsoft.PowerShell --installer-type wix --source winget`）を入れる。Microsoft Store 版を入れると、Claude Code の PowerShell ツールが実行前の構文チェックで「コマンド ラインが長すぎます」と失敗し、コマンドが実行されなくなる（PR #150 の Design マシンの検証）。

```
pwsh -NoProfile -File tools/claude/survey-permission-prompts.ps1
```

- `~/.claude/projects/**/*.jsonl` のうち新しい順に 50 件（`-MaxFiles` で変更）を読む。記録は `cleanupPeriodDays`（ユーザー設定）の日数で消えるので、それより前の分は残っていない
- 許可リストは、ユーザー設定（`~/.claude/settings.json`、`settings.local.json`）、repo ルートの `.claude/settings.json`、`unity/.claude/settings.json`、`unity/.claude/settings.local.json` を読む。worktree から実行するときは、`-RepoRoot` に本体のフォルダを指定する（`settings.local.json` は git 管理外で worktree に無いため）。ただし本体のフォルダが main より古いブランチにあると、新しい許可リストで判定されない。そのときは `unity/.claude/settings.local.json` を worktree にコピーし、`-RepoRoot` を付けずに worktree から実行する
- 出力は「承認画面の原因」「許可リストに無い MCP ツール」「ツール別の呼び出し回数」の 3 つ。結果は下の「集計結果」にマシンごとの節を作って貼る

週次の集計（毎週日曜。scheduled task「承認画面の週次集計のリマインド（OWMechTest）」が依頼文を通知し、人間が各マシンのセッションに送る）:

- 2 台が同じ節を編集するので、Logic マシン → Design マシンの順に 1 台ずつ行う。Logic マシンの PR をマージしてから、Design マシンに依頼する
- マシンは担当（Logic / Design。Remote Control のセッション名 `OWMechTest-<担当>-<識別名>`）で呼ぶ。2026-11-29 までは「マシン A」（Logic）、「マシン B」（Design）と書いていた
- 各マシンは main を最新にしてから集計し、「週次の集計（YYYY-MM-DD）」の節が無ければ作り、あれば自分のマシンの欄だけを足す（ほかのマシンの欄は変えない）
- 書くこと: 対象のセッション数、Bash / PowerShell の呼び出し回数と承認画面の見込み件数、原因の上位、許可リストに無い MCP ツール、前回と比べた増減。フックの拒否をすり抜けている書き方や新しい原因は、改修の候補として書くだけにする（設定やフックは直さない）
- PR はマシンごとに `docs/permission-survey-weekly-YYYY-MM-DD-<担当>` ブランチ（担当は `logic` / `design`）で作り、このファイルだけを変更する（ラベル `Management`、マージは人間が行う）

判定の限界:

- 記録には承認画面が実際に出たかどうかが残らないので、今の許可リストで判定し直した「見込み」の件数になる
- PowerShell のコマンドレット（`Get-Content`、`Select-Object` など）を Claude Code が自動で許可するかは確かめていない。PowerShell の件数は多めに出ている可能性がある
- 複数行の引用符（コミットメッセージや PR 本文）を含むコマンドは、行の途中を別のコマンドと誤判定することがある（「許可リストに無い: Closes」のような行）

## 集計結果

### Logic マシン（2026-11-15）

対象は 16 セッション。Bash 196 回 / PowerShell 85 回のうち、承認画面が出たと見込まれるのは Bash 63 回 / PowerShell 47 回。

| # | 原因 | 件数 | 例 | 対策の状況 |
|---|---|---|---|---|
| 1 | `cd` と git / gh をつないだ | 25 | `cd /c/.../OWMechTest && gh issue view 66 ...` | PR #146 のフックで拒否する |
| 2 | `git -C` | 17 | `git -C .. status --short; git -C .. branch ...` | PR #146 のフックで拒否する |
| 3 | `gh issue edit` / `gh pr edit` | 12 | `gh issue edit 66 --body-file ...` | 書き込みなので承認が出てよい |
| 4 | PowerShell の変数代入・here-string | 9 | `$d = git diff ...; ($d \| Where-Object ...)` | CLAUDE.md にルールはあるが、フックでは拒否していない |
| 5 | `Start-Sleep` での待機 | 7 | `Start-Sleep -Seconds 10` | 未対応 |
| 6 | 待機のループ・コマンド置換 | 7 | `for i in $(seq 1 40); do ... unity status ...` | 未対応 |
| 7 | シェルでのファイル書き込み（`>`、`sed -i`、heredoc） | 7 | `gh issue view 66 ... > issue66-body.md` | PR #146 で「Write / Edit を使う」ルールを追加 |
| 8 | PowerShell のパイプ（`Select-String`、`Select-Object`、`ConvertFrom-Json`、`Out-String`） | 約 8 | `git diff ... \| Select-String '^-'` | CLAUDE.md にルールはあるが、フックでは拒否していない |
| 9 | `git worktree add` | 4 | | PR #146 で許可リストに追加 |
| 10 | `unity open` / `unity command` | 2 | | PR #146 で許可リストに追加 |

許可リストに無い MCP ツール:

| ツール | 件数 | 読み取り系か |
|---|---|---|
| `mcp__claude-code-remote__send_message` | 21 | いいえ（メッセージを送る） |
| `mcp__claude-code-remote__create_session` | 9 | いいえ（セッションを作る） |
| `mcp__claude-code-remote__get_session` | 5 | はい |
| `mcp__claude-code-remote__list_environments` | 2 | はい |
| `mcp__claude-code-remote__list_events` | 2 | はい |
| `mcp__claude-code-remote__list_sessions` | 1 | はい |

わかったこと:

- 承認画面の大半は、許可リストに無いコマンドではなく、つなぎ方（`cd` と git、`git -C`、変数代入、パイプ）とシェルでの書き込みが原因。許可リストに足して効く読み取り系のコマンドは、ほぼ無い
- `git -C` は、Bash の単独の呼び出しならユーザー設定の `Bash(git *)` で通る。承認が出るのは、ほかのコマンドとつないだときと PowerShell のとき
- 待機（`Start-Sleep`、`unity status` のループ）は、Unity の起動やテストの完了を待つときに出ている

### Design マシン（2026-11-15）

対象は 29 セッション（2026-11-10 以降）。Bash 435 回 / PowerShell 240 回のうち、承認画面が出たと見込まれるのは Bash 261 回 / PowerShell 112 回。記録の多くは PR #146 のマージ前のもの。集計したセッション自身の呼び出し（PowerShell 7 を探す・起動する数回）も含む。

| # | 原因 | 件数 | 例 | 対策の状況 |
|---|---|---|---|---|
| 1 | `cd` と git / gh をつないだ | 144 | `cd /c/.../OWMechTest && git status --short && git fetch origin main` | PR #146 のフックで拒否する |
| 2 | `git -C` | 39（PowerShell 29 / Bash 10） | `git -C C:/.../wt-bc add CLAUDE.md ...` | PR #146 のフックで拒否する |
| 3 | ループ（`for` で Issue をまとめて読むなど） | 33 | `for n in 130 132 133 ...; do gh issue view $n ...; done` | 未対応 |
| 4 | PowerShell の変数代入・here-string（`$env:Path` を含む） | 29 | `$b = gh issue view 66 ... ; $b = $b.Replace(...)` | CLAUDE.md にルールはあるが、フックでは拒否していない |
| 5 | PowerShell のパイプ・コマンドレット（`Get-Content`、`Select-Object`、`Out-String`、`Out-File`、`Test-Path` など） | 約 28 | `Get-Content ...cs.meta \| Select-String guid` | CLAUDE.md にルールはあるが、フックでは拒否していない |
| 6 | Bash のシェル変数の代入・`export`（長いパスを変数に入れる） | 24 | `SP="/c/Users/.../scratchpad"; ...`、`export PATH=...; gh issue list ...` | 未対応 |
| 7 | git / gh の書き込み（`gh issue edit` / `create`、`gh pr create`、PowerShell での `git push` / `git checkout`） | 16 | `gh issue edit 66 --body-file ...` | 書き込みなので承認が出てよい。複数行の本文の誤判定（「許可リストに無い: Closes」など）を 7 件含む |
| 8 | シェルでのファイル書き込み（`>`、`sed -i`、`cat > ... <<EOF`、`mkdir`、`rm`、`cp`） | 15 | `gh issue view 66 ... > issue66.md` | PR #146 で「Write / Edit を使う」ルールを追加 |
| 9 | スクリプト・別のシェルの起動（`powershell -File`、`uv run python`、`pwsh`） | 18 | `powershell -NoProfile -ExecutionPolicy Bypass -File .claude/scripts/switch-to-blender.ps1`（PowerShell ツールから） | Bash からの `switch-to-*.ps1` だけ許可リストにある |
| 10 | プロセスの確認・待機（`tasklist`、`time`、`Start-Sleep`、UI Automation） | 10 | `unity status ...; tasklist //FI "IMAGENAME eq Unity.exe"` | 未対応 |
| 11 | コマンド置換 `$(...)` | 9 | `g=$(grep guid ...cs.meta \| awk ...); grep -rl "$g" Assets` | 未対応 |

許可リストに無い MCP ツール:

| ツール | 件数 | 読み取り系か |
|---|---|---|
| `mcp__blender__execute_blender_code` | 27 | いいえ（任意のコードを実行する） |
| `mcp__claude-code-remote__get_session` | 18 | はい |
| `mcp__claude-code-remote__create_session` | 12 | いいえ（セッションを作る） |
| `mcp__claude-code-remote__send_message` | 11 | いいえ（メッセージを送る） |
| `mcp__claude-code-remote__list_events` | 10 | はい |
| `mcp__claude-code-remote__archive_session` | 7 | いいえ（セッションをアーカイブする） |
| `mcp__unity-mcp__simulate_key` | 3 | いいえ（Play 中に入力を送る） |
| `mcp__claude-code-remote__list_environments` | 2 | はい |
| `mcp__claude-code-remote__list_sessions` | 2 | はい |
| `mcp__claude-code-remote__interrupt_session` | 2 | いいえ |
| `mcp__unity-mcp__delete_asset`、`quit`、`mcp__blender__execute_blender_code_for_cli` | 各 1 | いいえ |

わかったこと:

- Logic マシンと同じく、承認画面の大半はつなぎ方が原因。`cd` と git / gh、`git -C` の 2 つで 183 件（承認画面の約半分）あり、PR #146 のフックが効けば次からは拒否と理由の表示に変わる
- Logic マシンに無かった原因として、ループで Issue をまとめて読む（33 件）、scratchpad などの長いパスをシェル変数に入れる（24 件）が多い。どちらも呼び出しを 1 つずつに分ければ承認画面は出ない
- PowerShell の `git -C`（29 件）は、管理用セッションが worktree を操作するときに出ている
- `mcp__blender__execute_blender_code` は、Logic マシンでは `settings.local.json` で許可しているが、Design マシンでは許可リストに無く、27 回承認している。「設定で気になった点」の任意のコードを実行できる許可と合わせて、どちらにそろえるか決める
- `claude-code-remote` の読み取り系（`get_session`、`list_events`、`list_sessions`、`list_environments`）は計 32 回で、改修の案 4 がそのまま効く

### 週次の集計（2026-11-29）

#### Logic マシン

対象は 16 セッション（最も古い記録の更新日 2026-11-16。PR #150 のマージ後の記録だけ）。Bash 216 回 / PowerShell 126 回のうち、承認画面が出たと見込まれるのは Bash 27 回 / PowerShell 18 回（計 45 回）。集計したセッション自身の呼び出し（`pwsh` でスクリプトを起動する 1 回）も含む。

前回（2026-11-15 の Logic マシン）との比較:

| 項目 | 前回 | 今回 | 増減 |
|---|---|---|---|
| セッション数 | 16 | 16 | ±0 |
| Bash の呼び出し / 承認画面の見込み | 196 / 63 | 216 / 27 | 呼び出し +20 / 承認 −36 |
| PowerShell の呼び出し / 承認画面の見込み | 85 / 47 | 126 / 18 | 呼び出し +41 / 承認 −29 |
| 承認画面の見込み（合計） | 110 | 45 | −65（約 6 割減） |

| # | 原因 | 件数 | 例 | 対策の状況 |
|---|---|---|---|---|
| 1 | `gh api`（読み取りの GET が大半。`InProgress` ラベルの付与など書き込みも 3 件） | 14（Bash 11 / PowerShell 3） | `gh api repos/star-globe/owmechtest/issues/211 --jq "{title, state, ...}"` | 未対応（新しい原因） |
| 2 | `gh issue comment`（着手のコメントなど） | 13（PowerShell 11 / Bash 2） | `gh issue comment 213 --repo star-globe/OWMechTest --body "着手: ..."` | 書き込みなので承認が出てよい（前回の `gh issue edit` に代わって上位に来た） |
| 3 | `git grep`（読み取り） | 6 | `git grep -n -E "SlotToCategory\|GunCategoryType\|..."` | 未対応（新しい原因） |
| 4 | `worklog/*` ブランチへの `git push` | 5（Bash 3 / PowerShell 2） | `git push -u origin worklog/issue-213` | 未対応。許可リストにあるのは `docs/*` だけ |
| 5 | `--jq` の中の `\|` を区切りと誤判定（`join`、`map`） | 4 | `gh issue list ... --jq ".[] \| \"\(.number) ... join(...)\""` | 集計スクリプトの誤判定。`gh issue list` は許可済みなので、実際には承認画面は出ていない見込み |
| 6 | その他（`git restore`、`rm`、`pwsh`） | 各 1 | `git restore ProjectSettings/...`、`rm .git-commit-msg.txt` | `git restore` は ask で意図どおり。`pwsh` は今回の集計の起動 |

前回の上位（`cd` と git / gh、`git -C`、PowerShell の変数代入・パイプ、`Start-Sleep`、ループ、シェルでの書き込み）は 0 件になった。

許可リストに無い MCP ツール:

| ツール | 件数 | 読み取り系か |
|---|---|---|
| `mcp__unity-mcp__simulate_key` | 19 | いいえ（Play 中に入力を送る） |
| `mcp__unity-mcp__eval_file` | 9 | いいえ（任意のコードを実行する） |
| `mcp__claude-code-remote__create_session` | 6 | いいえ（意図どおり承認画面を残す） |
| `mcp__unity-mcp__set_serialized_field` | 6 | いいえ（アセット・シーンを書き換える） |
| `mcp__unity-mcp__wait_for` | 5 | はい（条件を待つだけ） |
| `mcp__unity-mcp__editor_focus` | 2 | ほぼ（Editor のウィンドウを前に出す） |
| `mcp__claude-code-remote__archive_session` | 1 | いいえ（意図どおり承認画面を残す） |
| `mcp__unity-mcp__set_tags_layers` | 1 | いいえ（プロジェクト設定を書き換える） |

前回の `get_session`、`list_events`、`list_sessions`、`list_environments` は許可リストに入り、0 件になった。`mcp__claude-code-remote__send_message` は 29 回呼ばれている。許可リストにあるので集計には出ないが、「許可リストでは止められない承認画面」のとおり毎回承認画面が出ていると見込まれる（前回 21 回より +8）。

改修の候補（設定・フックは直していない）:

- フックの拒否をすり抜けている書き方は見つからなかった（拒否の対象の書き方は 0 件）
- `gh api` の読み取り（新しい原因）: 作業用セッションが Issue の内容とラベルを `gh api` で読んでいる。`gh api` は `-f` / `-X` で書き込めるので、まとめて許可はできない。読み取りは `gh issue view --json` を使うようルールに書くか、フックで `gh api`（`-X` / `-f` / `--method` の無いもの）を判定して許可するかを決める
- `git grep`: 読み取りだけなので許可リストに足せる。または Grep ツールを使うようルールに書く
- `worklog/*` への push: 作業ログのブランチ名が `worklog/issue-*` と `docs/issue-*-log` で分かれている。名前を `docs/` にそろえるか、`git push -u origin worklog/*` を許可リストに足す
- `mcp__unity-mcp__wait_for` / `editor_focus`: 読み取り・待機なので許可リストに足せる。`simulate_key`（19 回、アニメーションの確認で多い）は Play 中の入力だけなので、許可するか決める
- 集計スクリプト: `--jq` の引用符の中の `|` を区切りとして扱わないようにすると、誤判定の 4 件が消える
- `send_message`: 回数が増えている。報告の時点を絞る（管理用セッションのポリシー）ほかに手はない

#### Design マシン

対象は 12 セッション（最も古い記録の更新日 2026-11-24。PR #150 のマージ後の記録だけ）。Bash 131 回 / PowerShell 63 回のうち、承認画面が出たと見込まれるのは Bash 21 回 / PowerShell 11 回（計 32 回）。集計したセッション自身の呼び出し（`hostname`、`pwsh` でスクリプトを起動する各 1 回）も含む。

前回（2026-11-15 の Design マシン）との比較:

| 項目 | 前回 | 今回 | 増減 |
|---|---|---|---|
| セッション数 | 29 | 12 | −17 |
| Bash の呼び出し / 承認画面の見込み | 435 / 261 | 131 / 21 | 呼び出し −304 / 承認 −240 |
| PowerShell の呼び出し / 承認画面の見込み | 240 / 112 | 63 / 11 | 呼び出し −177 / 承認 −101 |
| 承認画面の見込み（合計） | 373 | 32 | −341（約 9 割減） |
| 呼び出し 100 回あたりの承認画面の見込み | 55 | 16 | −39 |

| # | 原因 | 件数 | 例 | 対策の状況 |
|---|---|---|---|---|
| 1 | `gh api`（読み取りの GET 9 件、`InProgress` ラベルの付与 3 件） | 12（Bash 9 / PowerShell 3） | `gh api repos/star-globe/OWMechTest/issues/212 --jq "{state: .state, labels: [...]}"` | 未対応（Logic マシンと同じ新しい原因） |
| 2 | `gh issue comment`（着手のコメント） | 6（Bash 3 / PowerShell 3） | `gh issue comment 169 --repo star-globe/OWMechTest --body "着手: ..."` | 書き込みなので承認が出てよい |
| 3 | シェルでのファイル操作（`mkdir`、`mv`、`cp`、`rm`） | 3 | `mkdir -p /c/.../Temp/issue212 && mv Assets/Temp/issue212_customize.png ...` | フックの対象外（新しい原因。下の改修の候補） |
| 4 | `Get-Process`（Unity / Blender の起動の確認） | 3 | `Get-Process -Name Unity,blender -ErrorAction SilentlyContinue` | 未対応（新しい原因） |
| 5 | `worklog/*` ブランチへの `git push` | 3（Bash 2 / PowerShell 1） | `git push -u origin worklog/issue-225` | 未対応。許可リストにあるのは `docs/*` だけ（Logic マシンと同じ） |
| 6 | スクリプト・別のプロセスの起動（`python -I`、`timeout ... uv run blender-mcp`、`pwsh`） | 3 | `timeout 20 uv --directory C:/blender_mcp/mcp run blender-mcp < /dev/null` | `pwsh` は今回の集計の起動。ほかは Blender MCP の接続確認と scratchpad のスクリプト |
| 7 | `--jq` の中の `\|` を区切りと誤判定 | 1 | `gh issue list ... --jq ".[] \| \"#\(...)\" ... join(...)"` | 集計スクリプトの誤判定。実際には承認画面は出ていない見込み |
| 8 | `hostname` | 1 | | 今回の集計でマシン名を確かめた 1 回 |

前回の上位（`cd` と git / gh 144 件、`git -C` 39 件、ループ 33 件、PowerShell の変数代入 29 件、パイプ約 28 件、シェル変数の代入 24 件、コマンド置換 9 件）は 0 件になった。

許可リストに無い MCP ツール:

| ツール | 件数（前回） | 読み取り系か |
|---|---|---|
| `mcp__blender__execute_blender_code` | 22（27） | いいえ（意図どおり承認画面を残す。「決めたこと」） |
| `mcp__claude-code-remote__create_session` | 5（12） | いいえ（意図どおり承認画面を残す） |
| `mcp__claude-code-remote__archive_session` | 1（7） | いいえ（意図どおり承認画面を残す） |
| `mcp__unity-mcp__wait_for` | 1（0） | はい（条件を待つだけ） |

前回の `get_session`（18）、`list_events`（10）、`list_environments`、`list_sessions`、`interrupt_session`、`simulate_key` などは 0 件になった（読み取り系は許可リストに入った）。`mcp__claude-code-remote__send_message` は 25 回呼ばれている（前回 11 回より +14）。許可リストにあるので集計には出ないが、「許可リストでは止められない承認画面」のとおり毎回承認画面が出ていると見込まれ、今回の承認画面の見込み（32 回）とほぼ同じ数になる。

改修の候補（設定・フックは直していない）:

- フックの拒否をすり抜けている書き方は見つからなかった（拒否の対象の書き方は 0 件）
- シェルでのファイル操作（新しい原因）: `mkdir -p ... && mv ...`、`cp`、`rm -r` がフックの対象外で、承認画面になっている。例はスクリーンショットを `Assets/Temp/` に保存してから `%TEMP%` に移したもので、「画像は `unity/ClaudeTemp/` に絶対パスで保存する」ルールに従っていなかった。ルールの徹底（`/unity-verify` や `Design` の手順で `save_path` の例を示す）か、フックで `mv` / `cp` / `mkdir` / `rm` を拒否して代わりのやり方を返すかを決める
- `Get-Process`（新しい原因）: Unity / Blender の起動の確認に使っている。読み取りだけなので許可リストに足せる。または `unity status` を使うようルールに書く
- `gh api` の読み取り・`worklog/*` への push: Logic マシンと同じ。Logic マシンの候補で一緒に決める
- `mcp__unity-mcp__wait_for`: Logic マシンと同じく、許可リストに足せる
- `send_message`: Design マシンでも 2 倍以上に増え、残った承認画面のうち最大の原因になっている。報告の時点を絞る（管理用セッションのポリシー）ほかに手はない

## 設定で気になった点（Logic マシン）

承認画面とは逆に、確認なしで通ってしまう設定。

| 設定 | 場所 | 気になる点 |
|---|---|---|
| `Bash(git *)` | ユーザー設定、`unity/.claude/settings.local.json` | `git branch -D`、`git clean`、`git checkout -- .`、main 以外への push も確認なしで通る。ask のルールで止まるのは `--force`、`-f`、`reset --hard`、`push origin main` だけ |
| `Bash(python3 -c ' *)` | ユーザー設定の `settings.local.json` | 任意のコードが実行できる |
| `mcp__blender__execute_blender_code` | `unity/.claude/settings.local.json` | 任意のコードが実行できる（Blender のファイルを書き換えられる） |
| `PowerShell(Remove-Item *)` | `unity/.claude/settings.local.json` の allow | プロジェクトの設定では ask。ask が優先されるので確認は出るが、どちらにするか決めておく |
| `mcp__UnityMCP__*`（12 件）、`mcp__unity-mcp__Unity_RunCommand` | `unity/.claude/settings.local.json` | 旧 UnityMCP プラグインのツール名で、今は使わない |
| その場限りの許可（特定の `gh pr create`、`xargs grep -l "<GUID>"`、`Get-ChildItem ...` の完全一致など） | `settings.local.json` の各所 | 二度と一致しないので不要 |

## 改修の内容

2 台の結果をもとに、次のように決めて改修した（PR #146 で済んでいた 1 を除く）。

### 決めたこと

| 項目 | 決定 |
|---|---|
| `mcp__blender__execute_blender_code` | 2 台とも承認画面を出す（任意のコードを実行でき、管理用セッションの「Blender のコマンドを評価して解説する」流れも承認画面を前提にしているため）。回数はモデリングのポリシーどおり 1 回の呼び出しにまとめて減らす |
| `claude-code-remote` の書き込み系 | `send_message` だけ許可する（送り先は自分のセッション）。ただし `send_message` は許可リストでは止められなかった（「許可リストでは止められない承認画面」）。`create_session`（コストがかかる）、`archive_session`（元に戻しにくい）、`interrupt_session` は承認画面を残す |
| `gh issue edit` / `gh pr edit` | すべての Issue / PR で許可する。変えられるのはタイトル・本文・ラベルなどで、本文は GitHub の編集履歴から戻せる。クローズ・削除・移動は別のコマンドなので許可しない |

### プロジェクトの設定で行ったこと

1. **フックを広げる**（`unity/.claude/hooks/block-compound-git.ps1` を `enforce-command-style.ps1` に改名）
   - git / gh が無くても、次の書き方を承認画面なしで拒否し、代わりのやり方を返す
     - ループ（A #6、B #3）
     - Bash のシェル変数の代入・`export`（B #6）
     - PowerShell の変数代入・here-string（A #4、B #4）
     - コマンド置換 `$(...)`（A #6、B #11）
     - PowerShell のパイプ（A #8、B #5）
     - シェルでのファイル書き込み（A #7、B #8）
     - `sleep` / `Start-Sleep` での待機（A #5、B #10）
   - 逃げ道: コマンドの末尾に `# 承認が必要: <理由>` があれば判定せず、通常の許可判定に回す。許可リストにあるコマンドや `sleep` のように確認なしで通るコマンドはそのまま実行され、それ以外は承認画面が出る（PR #150 の Design マシンの検証）
2. **待機用のスクリプトを追加する**: `unity/.claude/scripts/wait-unity-ready.ps1`
   - Unity が起動していなければ起動し、`ready` まで待つ。Blender が起動中なら起動しない
   - 許可リストに追加し、CLAUDE.md と `/unity-verify` から案内する
3. **許可リストに足す**（`unity/.claude/settings.json` と repo ルートの `.claude/settings.json`）
   - `mcp__claude-code-remote__get_session`、`list_sessions`、`list_events`、`get_event`、`list_environments`、`send_message`
     - `send_message` の行は効いていない（「許可リストでは止められない承認画面」）。害はないので残している
   - `gh issue edit *`、`gh pr edit *`、`git push -u origin docs/*`、PowerShell の `gh pr checks *`
   - PowerShell ツールからの `switch-to-blender.ps1` / `switch-to-unity.ps1` / `wait-unity-ready.ps1`（`unity/` のみ）
4. **ask に足す**（ユーザー設定の `Bash(git *)` などより優先される）
   - `git branch -D`、`git clean`、`git checkout --`、`git restore`、`git stash drop`
   - `git push *origin main*`（それまでの `git push origin main*` は `git push -u origin main` に当てはまらなかった）

### 2 回目の改修（2026-11-29）

2026-11-29 の週次の集計（2 台で承認画面の見込み 77 件、ほかに `send_message` が 54 回）の改修の候補から、次のように決めて改修した。

| # | 原因（2 台の合計） | 決定 | 変えたところ |
|---|---|---|---|
| 1 | `gh api`（26 件） | `/issue-start` のラベルの付与が `gh api .../labels -f ...` だったのが主な原因。`gh issue edit --add-label` に変え、Issue の読み取りも `gh issue view` / `gh issue list` を使うようにする。フックで、`gh api` での Issue の読み取り・ラベルの付与（`repos/<owner>/<repo>/issues`、`issues?...`、`issues/<番号>`、`issues/<番号>/labels`）を拒否して代わりのやり方を返す。クラウドのセッション（`CLAUDE_CODE_REMOTE=true`）は `gh api` しか使えないので対象外。PR のコメントなど、ほかの `gh api` は承認画面を残す | `enforce-command-style.ps1`、`/issue-start`、CLAUDE.md |
| 2 | `worklog/*` への push（8 件） | 作業ログのブランチ名を `docs/issue-{番号}-log` に決める。許可は増やさない | CLAUDE.md の「4. マージ後の記録・クローズ」 |
| 3 | `gh issue comment`（19 件） | `gh issue comment * --repo star-globe/OWMechTest *` を許可する（`gh issue edit` が許可済みなのとそろえる。着手のコメントは着手の承認の後に出すので、確認が二重になっていた）。`--repo` は番号の後に書く | 両方の `settings.json`、`/issue-start`、CLAUDE.md |
| 4 | `git grep`（6 件）・`Get-Process`（3 件） | 読み取りだけなので許可する（`Get-Process` は `unity/` のみ） | 両方の `settings.json` |
| 5 | Unity MCP の `wait_for`（6 件）・`editor_focus`（2 件）・`simulate_key`（19 件） | 許可する（`simulate_key` は Play 中の入力だけ） | `unity/.claude/settings.json` |
| 6 | シェルでのファイル操作（3 件） | 画像を `unity/ClaudeTemp/` 以外に保存して移していたのが原因。`save_path` の例を CLAUDE.md に書く。フックは増やさない | CLAUDE.md |
| 7 | 集計スクリプトの誤判定（5 件） | 二重引用符の中の `\"` を引用符の終わりとみなさないようにし、`--jq` の中の `\|` を区切りと誤判定しないようにする。フックの同じ処理もそろえる | `survey-permission-prompts.ps1`、`enforce-command-style.ps1` |
| 8 | `send_message`（54 回） | 作業用セッションの報告を「方針の提示・PR の作成（PR を作らない作業は完了）・判断待ち」の 3 つの時点にし、途中経過は送らない | `docs/management-session-policy.md`、`/run-worker`、CLAUDE.md |

承認画面を残すもの: `eval_file`、`set_serialized_field`、`set_tags_layers`、`execute_blender_code`、`create_session`、`archive_session`、`git restore`。

次の週次の集計（2026-12-06）で、`gh api`・`gh issue comment`・`worklog/*` が 0 件になったか、`send_message` の回数が減ったかを確かめる。

### 許可リストでは止められない承認画面

`mcp__claude-code-remote__send_message` は、両方の `settings.json` の `allow` に入れても、呼ぶたびに承認画面が出る（2026-11-15、Logic マシンの作業用セッションで確認）。

- 確認した例: デバッグ用タスクのセッション（`session_01LnjZSZJeiBqHezLcvAxx6L`）が、16:03 UTC に管理用セッションへ報告を送ったとき
  - このセッションは許可の追加（`6eca0a2`）より後に作られ、`unity/` の `.mcp.json` とスキルも読み込んでいた。設定が読まれていないせいではない
- 承認の要求（`list_events` の `control_request`、`subtype: can_use_tool`）に `"suppress_always_allow_rule": true` が付いている。ツール側（`claude-code-remote` の MCP サーバー）が「常に許可」のルールを適用させない指定で、承認画面にも「常に許可」が出ない
- 別のセッションに指示を送り込める操作のため、人間の確認を必須にしていると思われる（推測）
- 影響: 作業用セッションが管理用セッションへ報告するたびに、作業用セッションの側で人間の承認が要る。報告の回数を減らすには、報告の時点（管理用セッションのポリシーの「7. 作業用セッションに指示を出す」）を必要なものに絞る
- 承認画面の原因を調べるときは、`list_events` の `kinds` に `control_request` を指定し、`can_use_tool` の要求を探す。結果は大きいので、ファイルに保存して `tool_name` と `suppress_always_allow_rule` を検索する

### 各マシンで行う片付け

git 管理外の設定なので、それぞれのマシンで行う。終わったらチェックを付ける。

| 片付け | 場所 | Logic | Design |
|---|---|---|---|
| `mcp__blender__execute_blender_code` の allow を消す | `unity/.claude/settings.local.json` | 該当なし（片付けの時点で既に無かった） | 該当なし |
| `Bash(git *)` を消す（必要な git 操作はプロジェクトの許可リストで足りる） | ユーザー設定（`~/.claude/settings.json`）、`unity/.claude/settings.local.json` | [x] | [x]（ユーザー設定にあった。`settings.local.json` には無し） |
| `Bash(python3 -c ' *)` を消す | `~/.claude/settings.local.json` | 該当なし（片付けの時点で既に無かった） | 該当なし（ファイルが無い） |
| `PowerShell(Remove-Item *)` の allow を消す（プロジェクトの設定で ask） | `unity/.claude/settings.local.json` | [x] | 該当なし |
| 旧 UnityMCP のツール名（`mcp__UnityMCP__*`、`mcp__unity-mcp__Unity_RunCommand`）を消す | `unity/.claude/settings.local.json` | [x] | 該当なし |
| その場限りの完全一致の許可（特定の `gh pr create`、GUID を含む `grep`、`Get-ChildItem ...` など）を消す | `settings.local.json` の各所 | [x] | [x]（`unity/.claude/settings.local.json` の `$env:Path = ...; gh issue list ...` で始まる 1 件） |

Logic マシンの片付け（2026-11-15）で消したもの: `Bash(git *)`（2 か所）、`PowerShell(Remove-Item *)`、旧 UnityMCP のツール名 14 件（`mcp__UnityMCP__*` 13 件と `mcp__unity-mcp__Unity_RunCommand`）、その場限りの許可 11 件（`gh pr create --title 'feat: SelectMenu→Briefing→Field …'`、`xargs grep -l "EntityId"`、`xargs grep -l "<GUID>"`、`docker --version` / `node --version` と対の `if ($?) …` 2 件、`Get-ChildItem …` の完全一致 4 件）。残したもの: `PowerShell(New-Item *)`、`PowerShell(claude mcp *)`、`Skill(update-config)`、`WebFetch(domain:api.github.com)`、`WebSearch`、Blender MCP の読み取り 2 件、GitHub MCP 4 件、`Read(...)` のパス指定。

片付けの後、しばらく作業してから「集計の手順」で集計し直すと、改修の効果を確かめられる。
