using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class ByteBrewSettingsUtility
{
	[MenuItem("Window/ByteBrew/Create ByteBrew GameObject")]
	public static void CreateByteBrewGameObject()
	{

		// Make sure the file name is unique, in case an existing Prefab has the same name.
		Object bytePref = AssetDatabase.LoadAssetAtPath("Assets/ByteBrewSDK/Prefabs/ByteBrew.prefab", typeof(GameObject));

		// Create the new Prefab.
		PrefabUtility.InstantiatePrefab(bytePref);
		EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
	}

	[MenuItem("Window/ByteBrew/Select ByteBrew settings")]
	public static void SelectSettings()
	{
		const string directory = "Assets/BrototoLocal/Resources";
		ByteBrewSettings asset = Resources.Load<ByteBrewSettings>("ByteBrewSettings");
		if (asset == null)
		{
			ExcludeLocalSettingsFromGit();
			Directory.CreateDirectory(directory);
			AssetDatabase.Refresh();
			asset = ScriptableObject.CreateInstance<ByteBrewSettings>();
			AssetDatabase.CreateAsset(asset, directory + "/ByteBrewSettings.asset");
		}

		EditorUtility.FocusProjectWindow();
		Selection.activeObject = asset;
	}

	private static void ExcludeLocalSettingsFromGit()
	{
		const string path = ".gitignore";
		string[] rules = { "/Assets/BrototoLocal/", "/Assets/BrototoLocal.meta" };
		if (File.Exists(path)) rules = rules.Except(File.ReadLines(path)).ToArray();
		if (rules.Length > 0) File.AppendAllText(path, "\n" + string.Join("\n", rules) + "\n");
	}
}
