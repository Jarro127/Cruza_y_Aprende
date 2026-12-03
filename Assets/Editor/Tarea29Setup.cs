using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Quita de la portada el aviso de revisión normativa. Se puede ejecutar de nuevo.
    // Repetirlo si se repiten los menús 1 (regenera MainMenu) o 13.
    public static class Tarea29Setup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        // El texto y el recuadro sombreado que le daba fondo.
        private static readonly string[] Hidden = { "MenuReviewWarning", "PortadaAviso" };

        [MenuItem("Tools/CruzaYAprende/24. Armar tarea 29")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 29.");
                return;
            }
            if (!File.Exists(MenuScene))
            {
                Debug.LogError("Ejecuta primero 'Armar tarea 4'.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            // Se ocultan, no se borran: el menú 13 todavía busca el texto al acomodar la portada.
            foreach (string name in Hidden)
            {
                GameObject target = Shared.FindObject(menu, name);
                if (target == null) throw new InvalidOperationException("MainMenu no tiene " + name);
                target.SetActive(false);
                EditorUtility.SetDirty(target);
                Shared.Record(target);
            }

            EditorSceneManager.MarkSceneDirty(menu);
            if (!EditorSceneManager.SaveScene(menu))
                throw new InvalidOperationException("No se pudo guardar " + menu.path);
            Debug.Log("Tarea 29 armada: aviso de revisión y su recuadro ocultos en la portada.");
        }
    }
}
