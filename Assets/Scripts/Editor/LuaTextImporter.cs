using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Game.Editor
{
    // Unity does not import .lua as TextAsset by default; keep the existing paths and GUIDs.
    [ScriptedImporter(1, "lua")]
    public class LuaTextImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            var script = new TextAsset(File.ReadAllText(context.assetPath));
            context.AddObjectToAsset("script", script);
            context.SetMainObject(script);
        }
    }
}
