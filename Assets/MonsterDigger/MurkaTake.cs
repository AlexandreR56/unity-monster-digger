#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using Brototo.Movement;
using Brototo.Gameplay;
using Brototo.Recording;

[DefaultExecutionOrder(9000)]
public class MurkaTake : MonoBehaviour
{
    const string fixture="Assets/MonsterDigger/Scenes/MurkaTake.local.unity";
    public static void Run()
    {
        if(File.Exists(fixture))throw new Exception("Existing fixture");
        var zone=EditorSceneManager.OpenScene("Assets/MonsterDigger/Scenes/Zone03_PutridSwamp.unity");
        var halos=FindObjectsByType<Brototo.Lighting.FakeLightSource>(FindObjectsSortMode.None).Where(r=>r.name=="Swamp lantern halo").ToArray();
        if(halos.Length!=8)throw new Exception("halos");
        foreach(var h in halos){
          var root=h.transform.root.Find("Lantern posts");
          h.transform.SetParent(root,true);
          h.transform.localScale=Vector3.one*1.4f;
          h.transform.localRotation=Quaternion.identity;
        }
        EditorSceneManager.MarkSceneDirty(zone);
        if(!EditorSceneManager.SaveScene(zone))throw new Exception("swamp");
        var scene=EditorSceneManager.OpenScene("Assets/MonsterDigger/Scenes/Main.unity");
        void Set(UnityEngine.Object target,string key,string text=null)
        {
            using var data=new SerializedObject(target);
            if(text==null)data.FindProperty(key).boolValue=false;
            else data.FindProperty(key).stringValue=text;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        Set(FindFirstObjectByType<GravediggerExploration>(),"persist");
        Set(FindFirstObjectByType<GameplayRecorder>(),"recordOnPlay");
        Set(FindFirstObjectByType<EconomyState>(),"saveSlot","murka-check-"+Guid.NewGuid().ToString("N"));
        new GameObject("Take").AddComponent<MurkaTake>();
        if(!EditorSceneManager.SaveScene(scene,fixture))throw new Exception("Fixture");
        EditorApplication.EnterPlaymode();
    }
    Camera cam;
    MediaEncoder encoder;
    Texture2D texture;
    RenderTexture buffer;
    bool record;
    int frames;
    double deadline;
    void Awake(){deadline=EditorApplication.timeSinceStartup+135;}
    IEnumerator Start()
    {
        Application.runInBackground=true;
        var pause=FindFirstObjectByType<BackgroundPause>();
        pause.enabled=false;
        pause.SendMessage("OnApplicationPause",false);
        pause.SendMessage("OnApplicationFocus",true);
        Time.timeScale=1f;
        Debug.Log("[Take] time "+Time.timeScale);
        var e=FindFirstObjectByType<GravediggerExploration>();
        var p=FindFirstObjectByType<PlayerMovement>();
        var lab=FindFirstObjectByType<LaboratoryController>();
        var parts=e.AnatomyCatalog.Where(a=>a && a.Family=="VioletSkeletonWarrior").OrderBy(a=>a.Slot).ToArray();
        Debug.Log("[Take] parts "+parts.Length);
        if(parts.Length!=6){EditorApplication.Exit(2);yield break;}
        for(int i=0;i<3;i++) ((List<RevivedMonster>)e.Monsters).Add(new RevivedMonster{id="demo"+i,parts=parts.Select(a=>a.DefinitionId).ToArray(),sources=new string[6],power=15,speed=10,health=90});
        e.MarkGateOpened();

        e.CreateCombatDrop("encounter/skeleton-king",parts[0],new Vector3(0,0,85),false);
        e.RememberTerritory(true,true,false,false);
        for(int i=0;i<35 && p.transform.position.z<77;i++) yield return new WaitForSecondsRealtime(1);
        yield return new WaitForSeconds(1);
        Debug.Log("[Take] spawn "+p.transform.position);
        if(!lab.TryWorldMapTravel(new Vector3(0,0,106))){EditorApplication.Exit(4);yield break;}
        cam=FindFirstObjectByType<PlayerCameraFollow>().GetComponent<Camera>();
        buffer=new RenderTexture(540,960,24);
        texture=new Texture2D(540,960,TextureFormat.RGBA32,false);
        cam.targetTexture=buffer;
        cam.aspect=540f/960;
        p.FollowRoute(new[]{new Vector3(-.8f,0,112.5f)});
        yield return new WaitForSeconds(1.75f);
        Debug.Log("[Take] boss "+GameObject.Find("murka-frankenstein")+" player "+p.transform.position);
        void Shot(string name){
        cam.Render();RenderTexture.active=buffer;texture.ReadPixels(new Rect(0,0,540,960),0,0);texture.Apply();
        File.WriteAllBytes("Temp-agent/Murka/"+name+".png",texture.EncodeToPNG());
        RenderTexture.active=null;
        }
        Shot("fixed");
        yield return new WaitForSeconds(.65f);
        Shot("fight");
        for(int i=0;i<24 && !e.HasCombatDrop("encounter/murka-frankenstein");i++)yield return new WaitForSeconds(1);
        yield return new WaitForSeconds(1);
        var wallet=FindFirstObjectByType<EconomyState>();
        Debug.Log("[Take] defeat "+e.HasCombatDrop("encounter/murka-frankenstein")+" coins "+wallet.Coins+" received "+wallet.HasClaimedCoinReward("victory/murka-frankenstein"));
        EditorApplication.Exit(0);
    }
    void Update(){if(EditorApplication.timeSinceStartup>deadline)EditorApplication.Exit(6);}
}
#endif
