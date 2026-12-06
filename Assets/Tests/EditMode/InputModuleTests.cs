using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public class InputModuleTests
    {
        [Test]
        public void GameScenesUseOnlyNewInputModulesWithPersistentActions()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            int modules = 0;
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
                {
                    var scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), OpenSceneMode.Single);
                    foreach (var module in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BaseInputModule>(true)))
                    {
                        Assert.That(module, Is.TypeOf<InputSystemUIInputModule>(), scene.path);
                        var input = (InputSystemUIInputModule)module;
                        Assert.That(AssetDatabase.Contains(input.actionsAsset), Is.True, scene.path);
                        Assert.That(input.point.action, Is.Not.Null, scene.path);
                        Assert.That(input.leftClick.action, Is.Not.Null, scene.path);
                        modules++;
                    }
                }
                Assert.That(modules, Is.EqualTo(14));
            }
            finally
            {
                if (setup.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
