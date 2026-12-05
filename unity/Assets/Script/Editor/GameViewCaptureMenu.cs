using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AdvancedGears
{
    /// <summary>
    /// ゲームビューのスクリーンショットを撮るメニュー（WarGame/Capture Game View、F12）。
    /// 保存先は unity/Screenshots/（Assets の外なので取り込まれない。git からは除外している）
    /// </summary>
    public static class GameViewCaptureMenu
    {
        private const string MenuPath = "WarGame/Capture Game View _F12";
        private const string OpenFolderMenuPath = "WarGame/Open Screenshots Folder";

        /// <summary>保存先のフォルダ名（プロジェクトのフォルダ = Assets の親の直下）</summary>
        public const string FolderName = "Screenshots";

        /// <summary>保存が終わるのを待つ時間（秒）。撮影はゲームビューの次の描画で行われる</summary>
        private const double WaitSeconds = 3.0;

        /// <summary>撮影した時刻からファイル名を作る（例: GameView_20261206_153000.png）</summary>
        public static string BuildFileName(DateTime time)
        {
            return $"GameView_{time:yyyyMMdd_HHmmss}.png";
        }

        private static string FolderPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, FolderName);

        [MenuItem(MenuPath, priority = 100)]
        public static void Capture()
        {
            Directory.CreateDirectory(FolderPath);
            var path = Path.Combine(FolderPath, BuildFileName(DateTime.Now));

            // ゲームビューの表示（Screen Space - Overlay の UI を含む）を、ゲームビューの解像度で保存する
            ScreenCapture.CaptureScreenshot(path);

            // 一時停止中や Play していないときも撮れるよう、ゲームビューを描画し直す
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            WaitForFile(path);
        }

        [MenuItem(OpenFolderMenuPath, priority = 101)]
        public static void OpenFolder()
        {
            Directory.CreateDirectory(FolderPath);
            EditorUtility.RevealInFinder(FolderPath + Path.DirectorySeparatorChar);
        }

        /// <summary>ファイルができたら保存先をログに出す。時間内にできなければ警告を出す</summary>
        private static void WaitForFile(string path)
        {
            var deadline = EditorApplication.timeSinceStartup + WaitSeconds;

            void Check()
            {
                if (File.Exists(path))
                {
                    EditorApplication.update -= Check;
                    Debug.Log($"[GameViewCapture] ゲームビューを保存しました: {path}");
                    return;
                }

                if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= Check;
                    Debug.LogWarning($"[GameViewCapture] 保存できませんでした。ゲームビューのウィンドウを表示してから撮り直してください: {path}");
                }
            }

            EditorApplication.update += Check;
        }
    }
}
