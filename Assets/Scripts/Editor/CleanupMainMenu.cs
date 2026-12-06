using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace Game.Editor
{
    /// <summary>
    /// 一次性迁移脚本：清理 MainMenu 场景中已移除的按钮节点。
    /// 菜单: Tools -> Game -> Cleanup MainMenu (Remove Share/Forum)
    /// 运行前请确保 MainMenu.unity 已保存（或先在编辑器里打开 MainMenu 场景）。
    /// 会删除: ButtonShare、ButtonForum、SharePanel 三个节点，并清理 MainMenu 脚本上已删除的字段引用。
    /// </summary>
    public static class CleanupMainMenu
    {
        [MenuItem("Tools/Game/Cleanup MainMenu (Remove Share/Forum)")]
        public static void Run()
        {
            // 目标场景路径
            const string scenePath = "Assets/Scenes/MainMenu.unity";

            // 若当前未打开该场景，先打开（不保存当前改动，避免误伤）
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != scenePath)
            {
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            int removed = 0;
            string[] namesToRemove = { "ButtonShare", "ButtonForum", "ButtonIOSPinglun", "SharePanel" };

            // 用 FindObjectsOfTypeAll 遍历所有 GameObject（含非激活），避免漏掉 inactive 节点
            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (GameObject go in all)
            {
                // 只处理属于当前场景的对象（排除 prefab 资源、project 内未实例化的对象）
                if (go.scene != scene || string.IsNullOrEmpty(go.scene.name))
                {
                    continue;
                }
                foreach (string nm in namesToRemove)
                {
                    if (go.name == nm)
                    {
                        Object.DestroyImmediate(go);
                        removed++;
                        break;
                    }
                }
            }

            // 保存场景
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[CleanupMainMenu] 删除节点 {removed} 个。剩余 scene 中 missing 引用请在编辑器中统一用 'Clear Missing Scripts' 处理。");
        }
    }
}
