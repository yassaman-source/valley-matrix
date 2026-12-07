#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Valley.Dialogue.EditorTools
{
    public class CharacterImportPreset : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Assets/Characters/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.importBlendShapes = true;
            importer.importAnimation = false;
        }
    }

    public static class CharacterPrefabSetup
    {
        static readonly string[] Emotions = { "Happy", "Sad", "Angry", "Surprised", "Shy" };

        [MenuItem("Valley/Build Dialogue Demo Scene")]
        public static void Build()
        {
            foreach (var id in new[] { "iris", "daphne", "margot", "marta", "finn", "orlando" })
            {
                var pascal = char.ToUpper(id[0]) + id.Substring(1);
                var dir = "Assets/Characters/" + pascal;
                Directory.CreateDirectory(dir);
                var controller = AnimatorController.CreateAnimatorControllerAtPath(dir + "/" + pascal + ".controller");
                var idle = controller.layers[0].stateMachine.AddState("Idle");
                controller.layers[0].stateMachine.defaultState = idle;
                var talk = controller.layers[0].stateMachine.AddState("Talk");
                controller.AddParameter("Talk", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Emotion", AnimatorControllerParameterType.Int);
                var toTalk = idle.AddTransition(talk);
                toTalk.AddCondition(AnimatorConditionMode.If, 0, "Talk");
                toTalk.hasExitTime = false;
                var toIdle = talk.AddTransition(idle);
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "Talk");
                toIdle.hasExitTime = false;
                for (var i = 0; i < Emotions.Length; i++)
                {
                    var st = controller.layers[0].stateMachine.AddState("Emote" + Emotions[i]);
                    var tr = idle.AddTransition(st);
                    tr.AddCondition(AnimatorConditionMode.Equals, i + 1, "Emotion");
                    tr.hasExitTime = false;
                    var back = st.AddTransition(idle);
                    back.hasExitTime = true;
                    back.exitTime = 0.9f;
                }
                var go = new GameObject(pascal);
                go.AddComponent<Animator>().runtimeAnimatorController = controller;
                var chat = go.AddComponent<AiChatClient>();
                var dlg = go.AddComponent<DialogueManager>();
                dlg.chat = chat;
                dlg.characterId = id;
                PrefabUtility.SaveAsPrefabAsset(go, dir + "/" + pascal + ".prefab");
                Object.DestroyImmediate(go);
            }
            EditorUtility.DisplayDialog("Valley", "Prefabs and animators written under Assets/Characters. Wire a Canvas Image to PortraitSwitcher in the scene, then press Play.", "OK");
        }
    }
}
#endif
