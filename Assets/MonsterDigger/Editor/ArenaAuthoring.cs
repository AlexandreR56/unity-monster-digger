using System.Linq;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class ArenaAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/";
        private const string Scenes = "Assets/MonsterDigger/Scenes/";
        private const string Components = "Assets/Layer Lab/GUI-TheStone/ResourceData/Sprites/Components/";
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        public static void Bake()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art+"ChestOak.png");
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            var oak = Load<Material>(Art+"ChestOak.mat");
            if (!oak)
            {
                oak = new Material(Load<Material>("Assets/PickUp items pack/Materials/Chest_wood.mat"));
                AssetDatabase.CreateAsset(oak,Art+"ChestOak.mat");
            }
            oak.mainTexture = Load<Texture2D>(Art+"ChestOak.png");
            if (oak.HasProperty("_BaseMap")) oak.SetTexture("_BaseMap",oak.mainTexture);
            EditorUtility.SetDirty(oak);
            var main = EditorSceneManager.OpenScene(Scenes+"Main.unity");
            var upgrades = All<MerchantUpgrades>(main).Single();
            var data = new SerializedObject(upgrades);
            var offer = data.FindProperty("offers").GetArrayElementAtIndex(5);
            var next = MerchantUpgrades.CommandOffer();
            offer.FindPropertyRelative("id").stringValue = next.id;
            var tiers = offer.FindPropertyRelative("levels");
            tiers.arraySize = next.levels.Length;
            for (int i=0;i<tiers.arraySize;i++)
            {
                var tier = tiers.GetArrayElementAtIndex(i);
                tier.FindPropertyRelative("price").intValue = next.levels[i].price;
                tier.FindPropertyRelative("value").floatValue = next.levels[i].value;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var sector = All<ArmySector>(main).Single();
            var frank = sector.swampEncounters.Single(e=>e.boss);
            frank.position.x = -2.4f;
            frank.arena.x = -8.4f;
            EditorUtility.SetDirty(sector);
            var catalog = Load<WorldMapCatalog>(Art+"UI/WorldMap/WorldMapCatalog.asset");
            catalog.territories.SelectMany(t=>t.landmarks).Single(p=>p.id=="murka-frankenstein").world = frank.position;
            EditorUtility.SetDirty(catalog);
            EditorSceneManager.SaveScene(main);
            foreach (var path in System.IO.Directory.GetFiles(Scenes,"Zone0*.unity"))
            {
                var scene = EditorSceneManager.OpenScene(path);
                int zone = scene.name[5]-'0';
                if (zone < 2 || zone > 5) continue;
                foreach (var r in All<MeshRenderer>(scene).Where(r=>r.name is "Chest_cap" or "Chest_base"))
                {
                    r.sharedMaterial = oak;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                var sign = All<TextMeshPro>(scene).Single(t=>t.name==$"Zone {zone:00} sign");
                var emblem = All<SpriteRenderer>(scene).Single(t=>t.name==(zone==2 ? "Skeleton King emblem" : $"Zone {zone:00} emblem"));
                var plaque = sign.transform.parent.Find("Entrance plaque");
                if (!plaque)
                {
                    plaque = new GameObject("Entrance plaque").transform;
                    plaque.SetParent(sign.transform.parent,false);
                    plaque.gameObject.AddComponent<SpriteRenderer>();
                }
                Vector3 center = new(0,3.48f,zone switch { 2=>23.35f, 3=>78.19f, 4=>128.99f, _=>186.99f });
                plaque.SetPositionAndRotation(center,sign.transform.rotation);
                var board = plaque.GetComponent<SpriteRenderer>();
                board.sprite = Load<Sprite>(Components+"Label/label_ribbon01_Demo_brown.png");
                plaque.localScale = new Vector3(3.35f/board.sprite.bounds.size.x,1f/board.sprite.bounds.size.y,1);
                sign.transform.position = center+Vector3.right*.3f-plaque.forward*.035f;
                sign.fontSize = 4.3f;
                sign.rectTransform.sizeDelta = new Vector2(1.7f,.63f);
                sign.color = new Color(1,.86f,.5f);
                sign.sortingOrder = 4;
                emblem.transform.position = center-Vector3.right*.83f-plaque.forward*.05f;
                emblem.transform.localScale = Vector3.one*(.84f/emblem.sprite.bounds.size.x);
                emblem.sortingOrder = 5;
                var entrance = plaque.GetComponent<EntrancePlaque>() ?? plaque.gameObject.AddComponent<EntrancePlaque>();
                entrance.board = board;
                entrance.caption = sign;
                entrance.portrait = emblem;
                if (zone==3) StormCourt(All<SwampWater>(scene).Single().transform);
                Debug.Log($"[Arena] {scene.name} sign {center} chests {All<GuardedCemeteryChest>(scene).Length}");
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            TreasureAuthoring.Bake();
        }

        private static Material Metal(string name, Color color, bool glow = false)
        {
            string path = Art+name+".mat";
            var mat = Load<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.color = color;
            mat.SetFloat("_Smoothness",.32f);
            if (glow)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",color*2.7f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void StormCourt(Transform root)
        {
            var tall = root.Find("Fadable landmarks");
            var old = tall.Find("Storm court and shoreline");
            if (old) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject("Storm court and shoreline").transform;
            group.SetParent(tall,false);
            var props = new CemeteryPropLibrary();
            var shore = SwampAuthoring.Shore;
            var random = new System.Random(934);
            float Roll() => (float)random.NextDouble();
            for (int i=1;i<shore.Length;i++)
            {
                if (i==19) continue;
                var a = shore[i];
                var b = shore[(i+1)%shore.Length];
                int n = Mathf.CeilToInt((a-b).magnitude/1.45f);
                for (int k=0;k<n;k++)
                {
                    var q = Vector2.Lerp(a,b,(k+.25f+.45f*Roll())/n);
                    if (Mathf.Abs(q.x)<3.15f) continue;
                    var outward = (q-new Vector2(0,102)).normalized;
                    props.Place(Roll()<.6f?"rock-large":"rock-medium",group,q+outward*(.16f+Roll()*.45f),
                        Roll()*360,1.05f+Roll()*1.34f);
                    if (k==0 || Roll()<.17f)
                        props.Place(i%2==0?"dead-tree-01":"dead-tree-02",group,q-outward*.55f,Roll()*360,2.4f+Roll()*2.75f);
                }
            }
            var iron = Metal("Storm iron",new Color(.22f,.19f,.32f));
            var copper = Metal("Storm copper",new Color(.82f,.46f,.19f));
            var arc = Metal("Storm plasma",new Color(.09f,.95f,.71f),true);
            Vector3 center = new(-2.4f,0,113.8f);
            Transform Part(PrimitiveType shape,Vector3 position,Vector3 size,Material mat)
            {
                var item = GameObject.CreatePrimitive(shape);
                Object.DestroyImmediate(item.GetComponent<Collider>());
                item.transform.SetParent(group,false);
                item.transform.position = position;
                item.transform.localScale = size;
                item.GetComponent<MeshRenderer>().sharedMaterial = mat;
                item.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return item.transform;
            }
            // Keep the walk mesh continuous. Paint one cutout surface and place coils beyond it.
            foreach (Transform child in root.Cast<Transform>().Where(c=>c.name.StartsWith("Murka vegetation") ||
                c.name=="Murka landmark details").ToArray()) Object.DestroyImmediate(child.gameObject);
            SwampAuthoring.DressAtlas(root);
            const string atlas = Art+"Swamp/StormFloor.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(atlas);
            importer.maxTextureSize = 1024;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            const string path = Art+"Swamp/StormFloor.mat";
            var floor = Load<Material>(path);
            if (!floor)
            {
                floor = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(floor,path);
            }
            floor.SetTexture("_BaseMap",Load<Texture2D>(atlas));
            floor.SetColor("_BaseColor",new Color(.83f,.83f,.9f));
            floor.SetFloat("_AlphaClip",1);
            floor.EnableKeyword("_ALPHATEST_ON");
            floor.renderQueue=2450;
            EditorUtility.SetDirty(floor);
            Part(PrimitiveType.Quad,center+Vector3.up*.055f,Vector3.one*8.6f,floor).rotation=Quaternion.Euler(90,0,0);
            foreach (float angle in new[]{45f,90f,270f,315f})
            {
                var turn = Quaternion.Euler(0,angle,0);
                var basePoint = center+turn*Vector3.forward*4.44f;
                props.Place("stone-post",group,new Vector2(basePoint.x,basePoint.z),angle,1.42f);
                Part(PrimitiveType.Cylinder,basePoint+Vector3.up*1.72f,new Vector3(.38f,.46f,.38f),iron);
                for(int l=0;l<5;l++)
                    Part(PrimitiveType.Cylinder,basePoint+Vector3.up*(1.46f+.135f*l),new Vector3(.69f,.038f,.69f),l==2?arc:copper);
                Part(PrimitiveType.Sphere,basePoint+Vector3.up*2.35f,Vector3.one*.64f,arc);
            }
        }
    }
}
